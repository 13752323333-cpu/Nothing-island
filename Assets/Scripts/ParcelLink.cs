using System;
using System.IO;
using System.Collections.Generic;
using Cell=UnityEngine.Vector3Int;

// Reliable edit stream over the paired BreezeRoom endpoint. Poses never wait
// for a page. Guests can only request an operation on a known revision.
internal sealed class ParcelLink : IDisposable {
    enum Tag : byte { Hello, State, Page, Receipt, Propose, Result }
    const int PerPage=64,PageCap=ParcelLand.Limit/PerPage;
    readonly BreezeRoom room;
    readonly ParcelLand mine;
    readonly Func<Order,string> execute;
    readonly Action<string> tell;
    readonly Dictionary<Cell,TileData> edits=new Dictionary<Cell,TileData>();
    readonly Dictionary<Cell,TileData> incoming=new Dictionary<Cell,TileData>();
    int session,serial,received,lastRequest,asked,waiting;
    int parts,got,stock,current,version,plans;
    byte[][] pages;
    double[] sent;
    bool[] have;
    double now,nextBurst,nextHello,nextState,retry,expiry,accept;
    bool greeted;
    byte[] request,response;
    internal bool allowed;
    internal ParcelLand guest;
    internal bool Guest=>room.Paired && !room.Host;
    internal bool Sending=>request!=null;
    internal bool CanWrite=>!Guest || guest!=null && allowed;
    internal ParcelLink(BreezeRoom r,ParcelLand own,Func<Order,string> perform,Action<string> notify){
        room=r;mine=own;execute=perform;tell=notify;session=r.Session;
        if(mine!=null)mine.Changed+=Track;
        room.ParcelIn=Receive;
    }
    public void Dispose(){
        if(mine!=null)mine.Changed-=Track;
        room.ParcelIn=null;
    }
    void Track(Cell q,TileData old,TileData v){
        if(greeted && room.Paired && room.Host)edits[q]=v;
    }
    void Renew(){
        if(session==room.Session)return;
        session=room.Session;allowed=greeted=false;guest=null;plans=0;
        serial=received=lastRequest=asked=waiting=0;
        request=response=null;pages=null;have=null;
        nextBurst=nextHello=nextState=accept=0;incoming.Clear();edits.Clear();
    }
    static byte[] Packet(Tag tag,Action<BinaryWriter> body){
        using var s=new MemoryStream();
        using var w=new BinaryWriter(s);
        s.Position=12;w.Write((byte)tag);body?.Invoke(w);
        return s.ToArray();
    }
    void Send(Tag tag,Action<BinaryWriter> write)=>room.ParcelOut(Packet(tag,write));
    void StartBatch(bool full){
        var source=full?mine.changes:edits;
        var cells=new List<KeyValuePair<Cell,TileData>>(source);
        edits.Clear();serial++;
        int count=Math.Max(1,(cells.Count+PerPage-1)/PerPage);
        pages=new byte[count][];sent=new double[count];waiting=count;
        for(int i=0;i<count;i++){
            pages[i]=Packet(Tag.Page,w=>{
                w.Write(serial);w.Write((ushort)i);w.Write((ushort)count);
                w.Write(mine.food);w.Write(mine.time);w.Write(mine.revision);
                for(int j=i*PerPage;j<Math.Min((i+1)*PerPage,cells.Count);j++)
                    ParcelLand.Write(w,cells[j].Key,mine.ForVisitor(cells[j].Key,cells[j].Value));
            });
        }
    }
    internal void Step(double clock){
        now=clock;Renew();
        if(!room.Paired)return;
        if(!room.Host){
            if(guest==null && now>=nextHello){Send(Tag.Hello,null);nextHello=now+1;}
            if(request!=null && now>expiry){request=null;tell("房主尚未回应，请稍后重试");}
            if(request!=null && now>=retry){room.ParcelOut(request);retry=now+.26;}
            return;
        }
        if(!greeted || mine==null)return;
        if(now>=nextState){
            nextState=now+.55;
            Send(Tag.State,w=>{w.Write(allowed && !mine.locked);w.Write(mine.time);w.Write((byte)mine.plans);});
        }
        if(now<nextBurst)return;
        nextBurst=now+.05;
        if(pages==null && (serial==0 || edits.Count>0))StartBatch(serial==0);
        if(pages==null)return;
        int budget=4;
        for(int i=0;i<pages.Length && budget>0;i++)if(pages[i]!=null && now>=sent[i]){
            room.ParcelOut(pages[i]);sent[i]=now+.28;budget--;
        }
    }
    internal string Ask(Order cmd){
        if(!Guest || !CanWrite)return "正在参观，岛主可以开启共建";
        if(request!=null)return "正在等房主确认";
        asked++;retry=0;expiry=now+4;
        request=Packet(Tag.Propose,w=>{
            w.Write(asked);w.Write(guest.revision);
            w.Write((byte)cmd.verb);w.Write((byte)cmd.kind);w.Write(cmd.turn);w.Write(cmd.offset);
            ParcelLand.WriteCell(w,cmd.a);ParcelLand.WriteCell(w,cmd.b);
        });
        return null;
    }
    void Receive(byte[] data){
        Renew();
        using var s=new MemoryStream(data);
        using var r=new BinaryReader(s);
        s.Position=12;
        try{
            var tag=(Tag)r.ReadByte();
            if(room.Host){
                if(mine==null)return;
                if(tag==Tag.Hello){greeted=true;return;}
                if(!greeted)return;
                if(tag==Tag.Receipt && pages!=null && r.ReadInt32()==serial){
                    int i=r.ReadUInt16();
                    if(i<pages.Length && pages[i]!=null){pages[i]=null;if(--waiting==0)pages=null;}
                }
                if(tag==Tag.Propose && data.Length==37){
                    int id=r.ReadInt32(),basis=r.ReadInt32();
                    if(id==lastRequest && response!=null){room.ParcelOut(response);return;}
                    if(id<=lastRequest || now<accept)return;
                    var op=new Order{verb=(Make)r.ReadByte(),kind=(Piece)r.ReadByte(),turn=r.ReadByte(),offset=r.ReadByte(),
                        a=ParcelLand.ReadCell(r),b=ParcelLand.ReadCell(r)};
                    accept=now+.09;lastRequest=id;
                    var error=!allowed?"岛主已关闭共建":basis!=mine.revision?"地块已改变，请再试一次":execute(op);
                    response=Packet(Tag.Result,w=>{w.Write(id);w.Write(error??"已在房主的世界完成");});
                    room.ParcelOut(response);
                }
            }else if(tag==Tag.State && data.Length==19){
                allowed=r.ReadBoolean();int seconds=r.ReadInt32();plans=r.ReadByte();
                if(guest!=null)guest.plans=plans;
                if(guest!=null && seconds>=0)guest.time=Math.Max(guest.time,seconds);
            }else if(tag==Tag.Result && request!=null && r.ReadInt32()==asked){
                var message=r.ReadString();
                if(message.Length<=64){tell(message);request=null;}
            }else if(tag==Tag.Page && data.Length>=33 && (data.Length-33)%14==0 && data.Length<=33+14*PerPage)
                ReadPage(r);
        }catch(Exception e)when(e is IOException || e is InvalidDataException || e is FormatException){}
    }
    void ReadPage(BinaryReader r){
        int seq=r.ReadInt32(),index=r.ReadUInt16(),total=r.ReadUInt16();
        void Ack()=>Send(Tag.Receipt,w=>{w.Write(seq);w.Write((ushort)index);});
        if(total<1 || total>PageCap || index>=total || seq<=0)return;
        if(seq==received){Ack();return;}
        if(seq!=received+1)return;
        int food=r.ReadInt32(),time=r.ReadInt32(),rev=r.ReadInt32();
        if(food<0 || food>99999 || time<0 || rev<0)return;
        if(have==null){
            parts=total;got=0;have=new bool[parts];stock=food;current=time;version=rev;
        }
        if(total!=parts || stock!=food || current!=time || version!=rev)return;
        if(have[index]){Ack();return;}
        while(r.BaseStream.Position<r.BaseStream.Length){
            ParcelLand.Read(r,out var q,out var v);
            incoming[q]=v;
        }
        have[index]=true;got++;
        if(got==parts){
            var site=guest??new ParcelLand();
            int n=site.changes.Count,a=site.animals,g=site.plants;
            foreach(var entry in incoming){
                var old=site.Get(entry.Key);var v=entry.Value;
                if(site.changes.ContainsKey(entry.Key))n--;
                if(!v.Equals(site.Natural(entry.Key)))n++;
                if(old.Animal)a--;if(v.Animal)a++;
                if(old.Crop || old.Tree)g--;if(v.Crop || v.Tree)g++;
            }
            if(n>ParcelLand.Limit || a>ParcelLand.MaxPets || g>ParcelLand.MaxLiving)return;
            site.time=Math.Max(site.time,current);
            foreach(var entry in incoming)site.SetFromHost(entry.Key,entry.Value);
            site.food=stock;site.revision=version;site.plans=plans;
            guest=site;received=seq;have=null;incoming.Clear();
        }
        Ack();
    }
}
