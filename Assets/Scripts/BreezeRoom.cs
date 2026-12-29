using System;
using System.IO;
using System.Net;
using System.Net.Sockets;

// Two peers, one guest. All messages are bounded snapshots. No listener while solo.
public sealed partial class BreezeRoom : IDisposable
{
    public struct Pose {
        public float x,y,z,yaw,speed,time;
        public int seeds;
        public byte mode,call;
        public byte pastime;
        public float poseAmount,posePhase;
        public bool male,hopping;
        // Optional extension. Zero is the original flight / furniture pose.
        internal ushort steed;
        internal bool tandem;
        internal sbyte pitch,bank;
        internal bool hasDay;
        internal float village;
    }
    public const int Port=42186;
    const int Protocol=0x33444c4b;
    UdpClient socket;
    IPEndPoint partner;
    double nextSend,lastSeen;
    int own,other;
    uint seq,received;
    bool extended,dayPeer;
    internal Action<byte[]> ParcelIn;
    internal int Session {get;private set;}
    const int ParcelTag=0x3148504b;
    internal void ParcelOut(byte[] data){
        if(!Paired || data.Length<13 || data.Length>1100)return;
        using(var w=new BinaryWriter(new MemoryStream(data))){
            w.Write(ParcelTag);w.Write(own);w.Write(other);
        }
        try{socket.Send(data,data.Length,partner);}catch(SocketException){}
    }
    public bool Host {get;private set;}
    public bool Online => socket!=null;
    public bool Paired {get;private set;}
    public Pose Friend {get;private set;}
    public string Status {get;private set;}="独自漫游";
    public static bool Lan(IPAddress address) {
        byte[] b=address.GetAddressBytes();
        return b.Length==4 && (b[0]==127 || b[0]==10 || b[0]==192 && b[1]==168 ||
            b[0]==172 && b[1]>=16 && b[1]<=31 || b[0]==169 && b[1]==254);
    }
    public void Open(string host,double now) {
        Dispose();
        Host=host==null;
        if(!Host) {
            if(!IPAddress.TryParse(host.Trim(),out IPAddress addr)||!Lan(addr)) {
                Status="请输入局域网 IPv4 地址";return;
            }
            partner=new IPEndPoint(addr,Port);
        }
        try {
            socket=new UdpClient(Host?Port:0);
            socket.Client.Blocking=false;
            own=Guid.NewGuid().GetHashCode(); other=0; seq=received=0;
            nextSend=0;lastSeen=now;
            Status=Host?"等候旅伴":"正在连接";
        } catch(SocketException){ Dispose();Status="无法打开房间，请检查端口"; }
    }
    public void Tick(Pose me,double now) {
        if(!Online)return;
        try {
            for(int n=0;n<24 && socket.Available>0;n++) {
                IPEndPoint sender=null; byte[] data=socket.Receive(ref sender);
                if(!Lan(sender.Address) || partner!=null && !partner.Equals(sender))continue;
                if(Paired && data.Length==20 && BitConverter.ToInt32(data,0)==BrushTag){ReadCast(data);continue;}
                if(Paired && data.Length>=13 && data.Length<=1100 && BitConverter.ToInt32(data,0)==ParcelTag){
                    if(BitConverter.ToInt32(data,4)==other && BitConverter.ToInt32(data,8)==own)ParcelIn?.Invoke(data);
                    continue;
                }
                if(data.Length!=42 && data.Length!=43 && data.Length!=46 && data.Length!=50 && data.Length!=54)continue;
                using(var r=new BinaryReader(new MemoryStream(data))) {
                    if(r.ReadInt32()!=Protocol)continue;
                    int id=r.ReadInt32();uint s=r.ReadUInt32();
                    if(Paired && (other!=id||s<=received))continue;
                    var p=new Pose{x=r.ReadSingle(),y=r.ReadSingle(),z=r.ReadSingle(),yaw=r.ReadSingle(),
                        speed=r.ReadSingle(),time=r.ReadSingle(),seeds=r.ReadInt32(),mode=r.ReadByte(),call=r.ReadByte()};
                    int flags=data.Length>=43?r.ReadByte():0;
                    if(data.Length>=46){
                        p.pastime=r.ReadByte();
                        if(p.pastime>9)continue;
                        p.poseAmount=r.ReadByte()/255f;
                        p.posePhase=r.ReadByte()/255f;
                    }
                    if(data.Length>=50){
                        p.village=r.ReadSingle();
                        if(!(p.village>=0 && p.village<DayPlan.Cycle))continue;
                        p.hasDay=true;
                    }
                    if(data.Length==54){
                        ushort mount=r.ReadUInt16();
                        p.tandem=(mount&0x8000)!=0;
                        p.steed=(ushort)(mount&0x7fff);p.pitch=r.ReadSByte();p.bank=r.ReadSByte();
                        if(p.tandem && (p.steed<=CloudSaddle.Upper || p.steed>CloudSaddle.Parade))continue;
                        if(p.steed==0 || p.steed>CloudSaddle.Count || p.mode!=1 || p.pastime!=0 ||
                            !(p.y>=48 && p.y<=CloudFlight.Ceiling+1) ||
                            Math.Abs((int)p.pitch)>48 || Math.Abs((int)p.bank)>48)continue;
                    }
                    if(flags>3)continue;
                    p.male=(flags&1)!=0;p.hopping=(flags&2)!=0;
                    if(!(Math.Abs(p.x)<=CloudFlight.HalfSpan+1 && Math.Abs(p.z)<=CloudFlight.HalfSpan+1 &&
                        (p.y>=-13 || DeepSea.Region(new UnityEngine.Vector3(p.x,p.y,p.z))>=0) && p.y<=CloudFlight.Ceiling+1 &&
                        Math.Abs(p.yaw)<10000 && p.speed>=0 && p.speed<80 && p.time>=0 && p.time<10000000
                        && p.mode<RayVoyage.FirstMode+RayVoyage.Count && p.seeds>=0 && p.seeds<262144))continue;
                    extended|=data.Length>=43;dayPeer|=p.hasDay;
                    other=id;received=s;partner=sender;Friend=p;lastSeen=now;Paired=true;Status="两人同行";
                }
            }
            if(now-lastSeen>6 && (Paired || !Host)) {
                if(!Host){Dispose();Status="连接中断，已回到单机";return;}
                ForgetPeer();Status="等候旅伴";
            }
            if(partner==null || now<nextSend)return;
            nextSend=now+.05;
            using(var m=new MemoryStream(54))
            using(var w=new BinaryWriter(m)) {
                w.Write(Protocol);w.Write(own);w.Write(++seq);
                w.Write(me.x);w.Write(me.y);w.Write(me.z);w.Write(me.yaw%360);w.Write(me.speed);w.Write(me.time);
                w.Write(me.seeds);w.Write(me.mode);w.Write(me.call);
                w.Write((byte)((me.male?1:0)|(me.hopping?2:0)));
                // A visiting pose travels first. Clients without furniture support
                // still accept the ordinary packet at the same sequence number.
                if(me.pastime!=0 || me.hasDay){
                    w.Write(me.pastime);
                    w.Write((byte)(me.poseAmount*255));
                    w.Write((byte)(me.posePhase*255));
                    if(me.hasDay){
                        w.Write(me.village);
                        // Send a compatible ordinary glide at the same sequence.
                        // A rider-capable peer uses the first packet; older peers
                        // still see both travellers at their actual coordinates.
                        if(me.steed>0){
                            w.Write((ushort)(me.steed|(me.tandem?0x8000:0)));w.Write(me.pitch);w.Write(me.bank);
                            socket.Send(m.GetBuffer(),54,partner);
                        }
                        socket.Send(m.GetBuffer(),50,partner);
                        if(dayPeer)return;
                    }
                    if(me.pastime!=0)socket.Send(m.GetBuffer(),46,partner);
                }
                byte[] b=m.GetBuffer();socket.Send(b,43,partner);
                // Old builds listen only for the 42-byte prefix. Both copies
                // share a sequence number so a new peer applies the pose once.
                if(!extended)socket.Send(b,42,partner);
            }
        } catch(SocketException e) {
            if(e.SocketErrorCode==SocketError.WouldBlock)return;
            Dispose();Status="网络不可用，已回到单机";
        }
    }
    void ForgetPeer(){Session++;partner=null;Paired=false;Friend=default;extended=dayPeer=false;}
    public void Dispose() {
        socket?.Close();socket=null;Host=false;ForgetPeer();
        Status="独自漫游";
    }
}
