using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

public sealed partial class CloudHavens {
    // Keep all four gardens within the existing landing and interaction radii.
    // The actual outline drives the upper grid, fringe and waterfall outlets.
    static float Rim(float a,int i){
        float outline=i switch {
            0=>.967f+.114f*Cos(3*a-.72f)+.041f*Sin(6*a),
            1=>.967f+.141f*Sin(5*a)+.029f*Cos(10*a),
            2=>.961f+.118f*Cos(4*a-.16f)+.045f*Sin(9*a),
            _=>.988f+.063f*Cos(8*a)+.058f*Sin(2*a)
        };
        return Radius[i]*(outline+.017f*Sin(13*a+i));
    }

    // Instead of converging on one point, successive shelves descend into a
    // ring of eroded teeth. Seal the lower lip for flight from underneath.
    static void Undercroft(ForestMesh m,Vector3[] rim,int i){
        var rock=C(i switch{0=>0x77839b,1=>0x886981,2=>0x427589,_=>0x3b447a});
        var vein=C(i switch{0=>0xead7a1,1=>0xe59791,2=>0x70d7bf,_=>0x9d86cf});
        int count=rim.Length;
        float fall=Radius[i]*(i switch{0=>.66f,1=>.57f,2=>.79f,_=>.83f});
        Vector3 Layer(int seg,int level){
            int j=seg%count;
            var q=rim[j];float a=j*Tau/count;
            float fins=.53f*Sin(5*a+i)+.28f*Cos(3*a)+.19f*Sin(13*a);
            float depth=fall*(1+.27f*fins+.038f*Cos(a*19));
            float bite=.059f*Sin(a*9+level*.5f);
            return level switch {
                0=>q,
                1=>q*.999f-up*(.82f+.23f*Sin(12*a)),
                2=>q*(.947f+.43f*bite)-up*depth*.212f,
                3=>q*(.865f+bite)-up*depth*.296f,
                4=>q*(.83f+bite)-up*depth*.32f,
                5=>q*(.748f+bite)-up*depth*.537f,
                6=>q*(.57f+bite)-up*depth*.612f,
                7=>q*(.528f+bite)-up*depth*.683f,
                8=>q*(.349f+bite)-up*depth*.83f,
                _=>q*(.132f+bite)-up*depth*.96f
            };
        }
        for(int j=0;j<count;j++){
            var shade=.91f+.12f*Sin(j*2.61f+i);
            for(int k=0;k<9;k++){
                var a=Layer(j,k);var b=Layer(j+1,k);var c=Layer(j+1,k+1);var d=Layer(j,k+1);
                var tint=k==0?C(Meadow[i])*.78f:k==3?vein*.88f:k==6?vein*.68f:
                    Color.Lerp(rock,ink,.068f*k)*shade;
                m.Facet(a,b,d,tint,6,true);
                m.Facet(b,c,d,tint*.92f,6,true);
            }
            m.Facet(Layer(j,9),Layer(j+1,9),-up*fall*1.14f,rock*.63f,6,true);
            var edge=Layer(j,2);
            var v=Rad(j*Tau/count);
            float wave=.5f+.5f*Sin(j*2.38f+i);
            if(j%3==0){
                var p=Layer(j,4);
                var tip=p-up*(2.1f+wave*fall*.42f)-v*(1.38f+wave);
                m.Tube(p+up*.68f,tip,1.67f,.29f,rock*.84f,6,6);
                if(i==3 || j%2==0)m.EchoShard(tip+up*1.28f,tip-up*(1.91f+wave*1.44f),.79f,vein,7,true);
            }
            for(int k=0;k<2;k++){
                var p=Vector3.Lerp(rim[j],rim[(j+1)%count],.49f*k)+v*.18f;
                var reach=m.Range(1.17f,i==1?9.8f:5.8f);
                var end=Vector3.Lerp(p,edge,.24f)-up*reach+v*.48f;
                m.Tube(p,end,.052f,.016f,C(0x38675d),4,12,false);
                for(int n=0;n<8;n++){
                    var u=Vector3.Lerp(p,end,n/8f);
                    var d=Rad(n*2.39f+j);
                    m.BankLeaf(u,d*.45f-up*.72f,Vector3.Cross(up,d)*.18f,C(Meadow[i])*m.Range(.79f,1.18f),2);
                }
                if(i==1 && k==1)m.Quill(end+up*.53f,end-up*.84f,Vector3.Cross(v,up)*.36f,v*.18f,C(Bud[i]),7);
            }
        }
    }

    static void Apron(ForestMesh m,int i){
        var tint=C(Bud[i]);
        var o=z*5;
        int count=i==3?28:i==1?10:16;
        for(int j=0;j<count;j++){
            float angle=(j+.5f)*Tau/count;
            var d=Rad(angle);
            var side=Vector3.Cross(up,d);
            float r=i==1?3.1f:2.92f;
            var start=o+d*(i==1?.41f:1.04f)+up*.132f;
            var end=o+d*r+up*.132f;
            m.Quill(start,end,side*(i==1?.523f:.172f),up*.005f,
                j%2==0?tint:Color.Lerp(ink,tint,.07f),10);
            var point=o+d*5.13f;
            m.Quill(point-d*.33f+up*.113f,point+d*.63f+up*.094f,side*.141f,up*.012f,
                j%2==0?gold:tint,10);
        }
        if(i==2)return;
        m.Hoop(o+up*.141f,x,z,.83f,.024f,gold,10,30);
        m.Hoop(o+up*.144f,x,z,.55f,.022f,tint,10,24);
    }

    static void Finish(MaterialPropertyBlock state,Transform root,int i,bool instrument){
        state.SetVector("_Harbor",new Vector4(i,instrument?1:0,Radius[i],0));
        state.SetColor("_Lantern",C(Bud[i]));
        root.GetComponent<MeshRenderer>().SetPropertyBlock(state);
    }
}
