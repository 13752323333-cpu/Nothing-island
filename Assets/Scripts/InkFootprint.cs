using UnityEngine;
using static UnityEngine.Mathf;

// One conformal patch under the giant. Resample on a new lock or landing,
// independent of render fps. No ground decal projector or camera depth copy.
internal sealed class InkFootprint : System.IDisposable {
    const int Rows=29;
    readonly Mesh sheet;
    readonly Material paint;
    readonly GameObject anchor;
    readonly Vector3[] points=new Vector3[Rows*Rows];
    int last=-1;
    Vector3 center,lastLair;
    float span;
    bool wasCasting;
    internal InkFootprint(){
        anchor=new GameObject("墨潮 · 落足");
        anchor.SetActive(false);
        sheet=new Mesh{name="墨潮 · 随坡墨痕"};sheet.MarkDynamic();
        int[] ids=new int[(Rows-1)*(Rows-1)*6];
        int n=0;
        for(int j=0;j<Rows-1;j++)for(int i=0;i<Rows-1;i++){
            int k=j*Rows+i;
            ids[n++]=k;ids[n++]=k+Rows;ids[n++]=k+1;
            ids[n++]=k+1;ids[n++]=k+Rows;ids[n++]=k+Rows+1;
        }
        sheet.vertices=points;sheet.triangles=ids;
        paint=new Material(Resources.Load<Shader>("Undertow"));
        anchor.AddComponent<MeshFilter>().sharedMesh=sheet;
        var renderer=anchor.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=paint;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
    }
    internal void Hide(){
        if(anchor.activeSelf)anchor.SetActive(false);
        last=-1;
    }
    internal void Draw(InkDuel duel){
        var b=duel.Forecast;
        bool charging=duel.Foes[0].Charging && duel.Retry<=0;
        bool attack=charging || duel.Exhaust>0;
        int cycle=duel.Cycle;
        if(last!=cycle || attack!=wasCasting || (lastLair-duel.Lair).sqrMagnitude>.25f){
            wasCasting=attack;lastLair=duel.Lair;last=cycle;
            Vector3 origin=attack?b.From-Vector3.up:duel.Lair;
            Vector3 end=attack?b.To-Vector3.up:duel.Lair;
            center=(end+origin)*.5f;
            span=(end-origin).magnitude*.5f+Max(4.7f,attack?b.Width+.76f:0);
            for(int j=0;j<Rows;j++)for(int i=0;i<Rows;i++){
                var p=center+new Vector3(2f*i/(Rows-1)-1,0,2f*j/(Rows-1)-1)*span;
                var route=end-origin;
                float u=Clamp01(Vector3.Dot(p-origin,route)/Max(.01f,route.sqrMagnitude));
                float level=Lerp(origin.y,end.y,u);
                p.y=level;
                float y=IslandContact.Surface(p,1.76f);
                p.y=(y>=level-.78f && y<=level+1.7f?y:level)+.125f;
                points[j*Rows+i]=p;
            }
            sheet.vertices=points;sheet.RecalculateBounds();
        }
        var ground=duel.BodyBase;
        if(attack && b.Move==InkBlow.Crush)ground.y=duel.Lair.y;
        var f=b.From;var t=b.To;
        paint.SetVector("_Start",new Vector4(f.x,f.z,b.Width,(float)b.Move));
        paint.SetVector("_Finish",new Vector4(t.x,t.z,b.Direction.x,b.Direction.z));
        paint.SetVector("_TimeMark",new Vector4(charging?duel.Charge:-1,duel.Exhaust/.63f,duel.Age,duel.Morph));
        paint.SetVector("_Shade",new Vector4(ground.x,ground.z,duel.BeastAxis.x,duel.BeastAxis.z));
        paint.SetVector("_Radii",new Vector4(Cos(InkForecast.HalfArc*Deg2Rad),InkForecast.Inner,
            duel.Threat.Form==InkForm.Crag?1:.57f,duel.Lull>0?1:0));
        if(!anchor.activeSelf)anchor.SetActive(true);
    }
    public void Dispose(){
        IslandResources.Free(anchor);IslandResources.Free(sheet);IslandResources.Free(paint);
    }
}
