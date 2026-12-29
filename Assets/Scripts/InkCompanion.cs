using UnityEngine;
using static UnityEngine.Mathf;

// A short-lived drawing instruction, never an attack request. It contains
// no target, inventory, damage, position or elapsed world time.
internal sealed class InkCompanion {
    const int Guard=22,Winding=23;
    readonly InkSigns display=new InkSigns();
    int session=-1,last=-1;
    float quiet;
    uint sequence;
    internal InkSigns Hands=>display;

    internal static bool Valid(uint value){
        int form=(int)(value&31);
        return form==Winding?value<4096: form>0 && form<=Guard && ((value>>5)&127)<=42;
    }
    internal static uint Pack(InkSigns hands){
        if(hands.hold.Held)return Winding|((uint)RoundToInt(hands.hold.Fill*127)<<5);
        var effects=hands.echoes;
        for(int i=effects.Count-1;i>=0;i--){
            var e=effects.items[i];
            if(e.age>.41f || e.kind!=InkEchoes.Kind.Guard && e.kind!=InkEchoes.Kind.Cast)continue;
            int form=e.kind==InkEchoes.Kind.Guard?Guard:e.sign==0?14+e.power:e.sign;
            int az=RoundToInt(Atan2(e.axis.x,e.axis.z)*128/PI)&255;
            int pitch=RoundToInt(Clamp01(e.axis.y*.5f+.5f)*63);
            return (uint)(form|RoundToInt(e.age*100)<<5|(e.serial&63)<<12|az<<18|pitch<<26);
        }
        return 0;
    }
    internal void Reset(){
        session=-1;last=-1;quiet=0;sequence=0;
        display.ClearField();
    }
    internal void Hide(int connection,uint packet){
        if(connection==session && sequence==packet && display.echoes.Count==0 && !display.hold.Held && display.Pulse<=0)return;
        Reset();session=connection;sequence=packet;
    }
    internal void Read(int connection,uint packet,uint stamp,Vector3 at,float dt){
        if(session!=connection){Reset();session=connection;}
        display.Tick(dt);
        quiet+=dt;
        if(packet==sequence){
            if(quiet>.27f){display.hold.Cancel();last=-1;}
            return;
        }
        quiet=0;sequence=packet;
        display.hold.Cancel();
        if(!Valid(stamp)){last=-1;return;}
        int form=(int)(stamp&31),age=(int)((stamp>>5)&127);
        if(form==Winding){
            display.hold.Read(true,true,true,InkHold.FullTime*(age/127f));
            return;
        }
        int id=(int)((stamp>>12)&63);
        if(last==id)return;
        last=id;
        float yaw=((stamp>>18)&255)*PI/128;
        float y=(stamp>>26)*(2f/63)-1;
        var dir=new Vector3(Sin(yaw),0,Cos(yaw))*Sqrt(Max(0,1-y*y))+Vector3.up*y;
        int power=form>14?form-14:1;
        if(form==Guard)display.echoes.Start(InkEchoes.Kind.Guard,at,dir,life:.38f);
        else{
            int sign=form<=14?form:0;
            if(sign==0)display.rhythm.Land(Min(4,power));
            display.BeginMotion(sign);display.riposte=power==7;
            display.echoes.Cast(at+dir*.17f,dir,sign,power);
        }
        display.echoes.items[display.echoes.Count-1].age=Min(.22f,age*.01f);
    }
}

public sealed partial class IslandGame {
    readonly InkCompanion partnerCast=new InkCompanion();
    void ReadPartnerCast(bool near,BreezeRoom.Pose pose,float dt){
        room.ShareCast(near && HandsFree && !ride.Active?InkCompanion.Pack(signs):0);
        if(!near || pose.pastime!=0 || pose.mode>=RayVoyage.FirstMode){
            friend.Signs=null;
            partnerCast.Hide(room.Session,room.CastSequence);
            return;
        }
        var source=CloudFlight.Nearest(new Vector3(pose.x,pose.y,pose.z),p,2*CloudFlight.HalfSpan);
        partnerCast.Read(room.Session,room.CastSequence,room.CastStamp,source+Vector3.up,dt);
        friend.Signs=partnerCast.Hands;
    }
}

// Optional, independent of day, mount and furniture pose formats. Existing
// games ignore 20-byte datagrams. Only the already paired endpoint is used.
public sealed partial class BreezeRoom {
    const int BrushTag=0x3158424b;
    readonly byte[] strokeData=new byte[20];
    int brushSession=-1;
    uint lastSent,lastReceived,gesture;
    bool sending;
    internal uint CastSequence=>brushSession==Session?lastReceived:0;
    internal uint CastStamp=>brushSession==Session?gesture:0;
    void CheckBrushSession(){
        if(brushSession==Session)return;
        brushSession=Session;
        lastSent=lastReceived=gesture=0;sending=false;
    }
    internal static void PutCast(byte[] bytes,int from,int to,uint frame,uint action){
        var dst=new System.Span<byte>(bytes);
        System.BitConverter.TryWriteBytes(dst,BrushTag);
        System.BitConverter.TryWriteBytes(dst.Slice(4),from);
        System.BitConverter.TryWriteBytes(dst.Slice(8),to);
        System.BitConverter.TryWriteBytes(dst.Slice(12),frame);
        System.BitConverter.TryWriteBytes(dst.Slice(16),action);
    }
    internal static bool TryCast(byte[] bytes,int from,int to,uint recent,uint last,out uint frame,out uint action){
        frame=action=0;
        if(bytes.Length!=20 || System.BitConverter.ToInt32(bytes,0)!=BrushTag ||
           System.BitConverter.ToInt32(bytes,4)!=from || System.BitConverter.ToInt32(bytes,8)!=to)return false;
        uint serial=System.BitConverter.ToUInt32(bytes,12),stamp=System.BitConverter.ToUInt32(bytes,16);
        if(serial<=last || (long)recent-serial>6 || (long)serial-recent>2 ||
           stamp!=0 && !InkCompanion.Valid(stamp))return false;
        frame=serial;action=stamp;return true;
    }
    void ReadCast(byte[] data){
        CheckBrushSession();
        if(TryCast(data,other,own,received,lastReceived,out uint frame,out uint action)){
            lastReceived=frame;gesture=action;
        }
    }
    internal void ShareCast(uint stamp){
        if(!Paired)return;
        CheckBrushSession();
        if(seq==lastSent || stamp==0 && !sending)return;
        lastSent=seq;sending=stamp!=0;
        PutCast(strokeData,own,other,seq,stamp);
        try{socket.Send(strokeData,strokeData.Length,partner);}
        catch(System.Net.Sockets.SocketException){} // Optional visuals never interrupt the normal pose stream.
    }
}
