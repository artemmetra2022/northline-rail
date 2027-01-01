using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim {
 // x is measured from the outside edge towards the centre of either windshield.
 // Endpoint functions drive BOTH the physical blade and the deposited-water/snow mask.
 internal sealed class WipeTrace39 {
    internal const int W=56,H=32;
    internal readonly float Width,Height;
    internal readonly byte[] Film=new byte[W*H];
    internal float Phase{get;private set;}
    internal int Revision{get;private set;}
    internal bool Visible{get;private set;}
    float carry;
    readonly bool low;
    internal WipeTrace39(float w,float h,bool parkLow=false){low=parkLow;Width=w;Height=h;}
    internal float PivotX=>Width*.09f;
    internal float PivotY=>-.014f;
    internal float Arm=>Width*.545f;
    internal float HalfBlade=>Width*.244f;
    internal static float Travel(float phase)=>(1f-(float)Math.Cos(phase*2*Math.PI))*.5f;
    internal float ArmDegrees(float phase)=>low?5f+56f*Travel(phase):9f+52f*Travel(phase);
    internal float EdgeDegrees(float phase)=>low?4f+26f*Travel(phase):13f+17f*Travel(phase);
    internal void Segment(float ph,out float ax,out float ay,out float bx,out float by){
        double a=ArmDegrees(ph)*Math.PI/180,b=EdgeDegrees(ph)*Math.PI/180;
        float mx=PivotX+Arm*(float)Math.Cos(a),my=PivotY+Arm*(float)Math.Sin(a);
        float dx=HalfBlade*(float)Math.Cos(b),dy=HalfBlade*(float)Math.Sin(b);
        ax=mx-dx;ay=my-dy;bx=mx+dx;by=my+dy;
    }
    void Erase(float ph){
        Segment(ph,out float ax,out float ay,out float bx,out float by);
        float dx=bx-ax,dy=by-ay,d=dx*dx+dy*dy;
        const float radius=.018f;
        int x0=Math.Max(0,(int)((Math.Min(ax,bx)-radius)*W/Width)),x1=Math.Min(W-1,(int)((Math.Max(ax,bx)+radius)*W/Width));
        int y0=Math.Max(0,(int)((Math.Min(ay,by)-radius)*H/Height)),y1=Math.Min(H-1,(int)((Math.Max(ay,by)+radius)*H/Height));
        for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
            int i=y*W+x;if(Film[i]==0)continue;
            float px=(x+.5f)*Width/W-ax,py=(y+.5f)*Height/H-ay;
            float k=Math.Max(0,Math.Min(1,(px*dx+py*dy)/d));px-=k*dx;py-=k*dy;
            if(px*px+py*py<=radius*radius)Film[i]=0;
        }
    }
    internal void Step(float dt,float wet,bool snow,bool on){
        if(!(dt>0)||float.IsNaN(wet))return;
        dt=Math.Min(.25f,dt);wet=Math.Max(0,Math.Min(1,wet));
        float rate=wet>.015f?(snow?39:56)*wet:-(snow?5:13);
        float delta=carry+dt*rate;int n=(int)delta;carry=delta-n;
        bool dirty=false;
        if(n!=0)for(int i=0;i<Film.Length;i++){
            int v=Math.Max(0,Math.Min(255,Film[i]+n));
            if(v!=Film[i]){Film[i]=(byte)v;dirty=true;}
        }
        if(on||Phase>0){
            float len=dt*.66f;if(!on)len=Math.Min(len,1-Phase);
            if(Visible||dirty){int count=Math.Max(1,(int)Math.Ceiling(len*155));for(int j=0;j<=count;j++)Erase(Phase+len*j/count);dirty=true;}
            Phase+=len;if(Phase>=1f-1e-6f)Phase=on?Math.Max(0,Phase-1):0;
        }
        if(dirty){Visible=false;for(int i=0;i<Film.Length;i++)if(Film[i]!=0){Visible=true;break;}Revision++;}
    }
 }
 internal sealed class SideSnow39 : IDisposable
 {
    readonly Mesh mesh;
    readonly MeshRenderer renderer;

    readonly Transform host72;
    SideVent72 sash72;
    bool linked72;
    int mask74;
    MaterialPropertyBlock film74;
    internal SideSnow39(Transform cab,Material weather,float centre,float offset,
        float sill,float top,float rear,float front,float rake=.04f,float corner=.075f)
    {
        host72=cab;
        var node=new GameObject("Снег на боковых стёклах",typeof(MeshFilter),typeof(MeshRenderer));
        node.transform.SetParent(cab,false);
        var vertices=new Vector3[8];
        var uv=new Vector2[8];
        var ids=new Vector2[8];
        for(int i=0;i<8;i++)
        {
            bool upper=i%4==1 || i%4==2;
            bool forward=i%4>=2;
            vertices[i]=new Vector3(centre+(i<4?-offset:offset),upper?top:sill,forward?front-(upper?rake:0):rear);
            uv[i]=new Vector2(forward?1:0,upper?1:0);
            ids[i]=new Vector2(i<4?2:3,corner);
        }
        mesh=new Mesh{name="Боковые окна",vertices=vertices,uv=uv,uv2=ids,
            triangles=new[]{0,1,2,0,2,3,4,5,6,4,6,7}};
        mesh.UploadMeshData(true);
        node.GetComponent<MeshFilter>().sharedMesh=mesh;
        renderer=node.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=weather;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.enabled=false;
    }

    internal void Show(bool snow,int open=0){
        renderer.enabled=snow;
        if(!snow)return;
        // The classic EP20 sash is a child of the weather host, unlike
        // the newer rig. ChS4T passes its own, curve-driven mask.
        if(!linked72){sash72=host72.GetComponentInChildren<SideVent72>();linked72=true;}
        if(sash72)open=sash72.OpenMask;
        if(mask74==open)return;
        mask74=open;
        if(film74==null)film74=new MaterialPropertyBlock();
        film74.SetVector("_Vent74",new Vector4(open&1,open>>1,
            sash72?sash72.Rear:7.94f,sash72?sash72.Front:8.69f));
        renderer.SetPropertyBlock(film74);
    }
    public void Dispose()
    {
        if(renderer)UnityEngine.Object.Destroy(renderer.gameObject);
        if(mesh)UnityEngine.Object.Destroy(mesh);
    }
 }
 internal sealed class WetPane39:IDisposable {
    internal Material SideFilm58=>mat;
    readonly SideSnow39 sides,quarter;readonly bool ed;
    WipeTrace39 trace;readonly WipeTrace39[] ends;int currentEnd;readonly List<Mesh> owned=new List<Mesh>();readonly Transform[] arm=new Transform[2],blade=new Transform[2];readonly Material mat;
    readonly Texture2D film;readonly MeshRenderer[] glass=new MeshRenderer[2];readonly Color32[] px=new Color32[WipeTrace39.W*WipeTrace39.H];
    float clock;int last=-1;bool wasSnow;
    static Material rubber,steel,boot;
    static Transform Child(Transform par,string name,Vector3 pos){var t=new GameObject(name).transform;t.SetParent(par,false);t.localPosition=pos;return t;}
    internal WetPane39(Transform cab,float outer,float bottom,float z,float width,float height,bool independentEnds=false,bool ed431=false,bool vl10=false,bool ermak=false,bool chs=false){
        ed=ed431||vl10||ermak||chs;
        trace=new WipeTrace39(width,height,ed);ends=independentEnds?new[]{trace,new WipeTrace39(width,height)}:new[]{trace};if(!rubber){rubber=Art.Surface("Щётка • графитовая резина",new Color(.052f,.061f,.067f),.01f,.23f);
            steel=Art.Surface("Рычаг • воронёная сталь",new Color(.18f,.204f,.22f),.56f,.38f);boot=Art.Surface("Кожух привода",new Color(.082f,.094f,.099f),.08f,.32f);}
        mat=new Material(Resources.Load<Shader>("WindRain"));film=new Texture2D(WipeTrace39.W,WipeTrace39.H,TextureFormat.RGBA32,false,true){name="След работающей щётки",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};mat.SetTexture("_Map",film);
        sides=chs?new SideSnow39(cab,mat,0,1.27f,3.37f,3.92f,8.13f,8.6f,.04f,.04f):ermak?new SideSnow39(cab,mat,0,1.485f,2.88f,3.49f,6.89f,7.32f,0,.045f):vl10?new SideSnow39(cab,mat,0,1.372f,3.325f,3.933f,6.525f,6.975f,.175f,.08f):ed?new SideSnow39(cab,mat,0,1.52f,1.01f,2.09f,-1.28f,.42f,.085f,.052f):independentEnds
            ?new SideSnow39(cab,mat,-.005f,1.563f,1.036f,1.686f,-.697f,-.216f,0,.03f)
            :new SideSnow39(cab,mat,0,1.428f,1.08f,1.91f,-.40f,.66f,.11f,.09f);
        if(independentEnds&&!ed&&!vl10&&!ermak&&!chs)
            quarter=new SideSnow39(cab,mat,-.004f,1.59f,1.036f,1.686f,-.027f,.53f,.168f,.03f);
        if(ermak)quarter=new SideSnow39(cab,mat,0,1.485f,2.88f,3.48f,7.52f,7.98f,.30f,.045f);
        for(int side=0;side<2;side++){
            var frame=Child(cab,side==0?"Левое лобовое стекло":"Правое лобовое стекло",new Vector3(side==0?-outer:outer,bottom,z));frame.localScale=new Vector3(side==0?1:-1,1,1);
            if(chs)frame.localRotation=Quaternion.Euler(-19.5f,side==0?-6:6,0);
            else if(ermak)frame.localRotation=Quaternion.Euler(-22.65f,0,0);
            else if(vl10)frame.localRotation=Quaternion.Euler(-16.5f,side==0?-9f:9f,0);
            else if(ed)frame.localRotation=Quaternion.Euler(-14.35f,0,0);
            var sheet=Child(frame,"Осадки • поверхность стекла",Vector3.zero);var mesh=new Mesh{name="Плоскость стеклоочистителя"};
            mesh.vertices=new[]{Vector3.zero,Vector3.up*height,new Vector3(width,height,0),Vector3.right*width};
            mesh.uv=side==0?new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right}:new[]{Vector2.right,Vector2.one,Vector2.up,Vector2.zero};
            var sid=new Vector2(side,0);mesh.uv2=new[]{sid,sid,sid,sid};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateBounds();mesh.UploadMeshData(true);owned.Add(mesh);
            sheet.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=sheet.gameObject.AddComponent<MeshRenderer>();glass[side]=r;r.sharedMaterial=mat;r.receiveShadows=false;r.shadowCastingMode=ShadowCastingMode.Off;r.enabled=false;
            var pivot=new Vector3(trace.PivotX,trace.PivotY,-.018f);var baseGeo=new CabGeometry(owned);baseGeo.Disc(boot,Vector3.zero,.032f,.018f);baseGeo.Disc(steel,Vector3.back*.012f,.013f,.009f);baseGeo.Build(frame,"Ось привода",pivot);
            float len=trace.Arm;var bar=new CabGeometry(owned);bar.Rod(steel,new Vector3(.012f,.012f,0),new Vector3(len*.66f,.014f,-.008f),.0085f);
            bar.Rod(boot,new Vector3(.015f,-.010f,.006f),new Vector3(len*.60f,-.008f,-.002f),.005f);
            bar.Rod(steel,new Vector3(len*.63f,.014f,-.008f),new Vector3(len,0,.006f),.006f);bar.Disc(boot,new Vector3(len,0,0),.017f,.012f);arm[side]=bar.Build(frame,"Двойной поводок",pivot);
            float h=trace.HalfBlade;var edge=new CabGeometry(owned);edge.Rod(steel,new Vector3(-h*.60f,.008f,.009f),new Vector3(0,.026f,0),.005f);edge.Rod(steel,new Vector3(0,.026f,0),new Vector3(h*.60f,.008f,.009f),.005f);
            edge.Plate(rubber,new Vector3(0,0,.014f),new Vector3(2*h,.012f,.007f),.003f,.001f);
            blade[side]=edge.Build(arm[side],"Подпружиненная щётка",new Vector3(len,0,0));
        } Pose();
    }
    internal void SelectEnd(bool rear){int next=rear&&ends.Length==2?1:0;if(next==currentEnd)return;currentEnd=next;trace=ends[next];last=-1;Pose();}
    void Pose(){float a=trace.ArmDegrees(trace.Phase),b=trace.EdgeDegrees(trace.Phase);for(int i=0;i<2;i++){arm[i].localRotation=Quaternion.AngleAxis(a,Vector3.forward);blade[i].localRotation=Quaternion.AngleAxis(b-a,Vector3.forward);}}
    internal void Advance(float dt,float wet,bool snow,bool on,int open=0){
        if(ends.Length==2)ends[currentEnd^1].Step(dt,wet,snow,false);trace.Step(dt,wet,snow,on);Pose();clock+=dt;
        sides.Show((snow||ed)&&wet>.018f,open);
        quarter?.Show(snow&&wet>.018f);
        if(ed)mat.SetFloat("_EdSideWet",wet);
        if(wasSnow!=snow){mat.SetFloat("_GlassSnow39",snow?1:0);wasSnow=snow;}
        if(trace.Revision!=last && (clock>=.05f||last<0)){for(int i=0;i<px.Length;i++){var b=trace.Film[i];px[i]=new Color32(b,b,b,255);}film.SetPixels32(px);film.Apply(false,false);last=trace.Revision;clock=0;}
        for(int i=0;i<2;i++)glass[i].enabled=trace.Visible;
    }
    public void Dispose(){sides.Dispose();quarter?.Dispose();foreach(var m in owned)if(m)UnityEngine.Object.Destroy(m);if(film)UnityEngine.Object.Destroy(film);if(mat)UnityEngine.Object.Destroy(mat);}
 }
}
