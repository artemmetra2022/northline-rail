using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static RailSim.SceneryMesh;

namespace RailSim
{
    // Physical mast and optics; passive lenses stay dark, only the commanded
    // aspect has a luminous mesh. No HUD, camera-facing sprites or Light objects.
    internal sealed class SignalOptics34
    {
        internal const float X=3.2f, Radius=.235f, LensZ=-.405f;
        const int Segments=32;
        internal sealed class Palette
        {
            readonly Material[] materials=new Material[4];
            static readonly Color32[] pigments={new Color32(9,255,92,0),new Color32(255,163,5,0),new Color32(255,14,6,0),new Color32(217,232,255,0)};
            internal static Color32 Pigment(Aspect a)=>pigments[(int)a];
            internal Palette(Material corridor)
            {
                // A Resources asset is included in Android builds; no Lit/emission
                // keyword variant is necessary. Three shared depth-tested colours.
                var shader=Resources.Load<Shader>("SignalOptic34");
                bool optical=shader&&shader.isSupported, lit=false;
                if(!optical)
                {
                    Debug.LogWarning("SignalOptic34 unavailable; using fixed-size physical aspect lenses");
                    shader=Shader.Find("Universal Render Pipeline/Lit");
                    lit=shader&&shader.isSupported;
                    if(!lit)shader=corridor.shader; // already used by the world; vertex pigment fallback
                }
                for(int i=0;i<materials.Length;i++)
                {
                    Color colour=pigments[i];
                    colour.a=1;
                    var mat=new Material(shader){name="Signal optic "+(Aspect)i};
                    if(optical)mat.SetColor("_SignalColor",colour);
                    else if(lit)
                    {
                        mat.color=colour;
                        mat.SetColor("_BaseColor",colour);
                        mat.EnableKeyword("_EMISSION"); // seeded by AndroidBuild's LitGlow
                        mat.SetColor("_EmissionColor",colour.linear*2f);
                    }
                    materials[i]=mat;
                }
            }
            internal Material For(Aspect a)=>materials[(int)a];
            internal void Dispose(){foreach(var m in materials)Object.Destroy(m);}
        }
        readonly MeshRenderer clear, caution, stop;MeshRenderer white37;bool yardOnly37;MeshRenderer[] originalLenses37;SosnovayaPack37 source37;
        bool yardWhite39;
        internal void SetYard37(bool allow){yardWhite39=allow;if(yardOnly37&&!allow)Set(Aspect.Stop);}
        internal void TickYard39(float clock){if(yardOnly37)Animate39(yardWhite39?(Aspect)3:Aspect.Stop,false,clock);}
        Aspect current=(Aspect)(-1);
        SignalOptics34(MeshRenderer g,MeshRenderer y,MeshRenderer r)
        {clear=g;caution=y;stop=r;}

        Aspect target39=(Aspect)(-1); float changeAt39,lastTime39;
        internal void Animate39(Aspect next, bool flash,float time){
            // Evaluate in simulation seconds, freezing even mid-flash on pause. A new stop is immediate.
            if(target39!=next||time<lastTime39){
                changeAt39=target39==(Aspect)(-1)||time<lastTime39?time-1:time;target39=next;
            }
            lastTime39=time;bool blank=next!=Aspect.Stop&&((time-changeAt39)<.075f||flash&&time%1.10f>=.60f);
            Set(blank?(Aspect)(-2):next);
        }
        internal void Set(Aspect a)
        {
            if((int)a==3&&!yardOnly37)a=Aspect.Stop;
            if(a==current)return;
            current=a;
            if(originalLenses37!=null)for(int i=0;i<4;i++)originalLenses37[i].sharedMaterial=i==(int)a?source37.lensOn[i]:source37.lensOff[i];
            if(clear!=null)clear.enabled=a==Aspect.Clear;
            if(caution!=null)caution.enabled=a==Aspect.Caution;
            if(stop!=null)stop.enabled=a==Aspect.Stop;
            if(white37!=null)white37.enabled=yardOnly37&&(int)a==3;
        }

        // Two-lens head admits clear/red, distant admits clear/yellow. The dark
        // housing, rim and hood are ordinary Corridor geometry in the rail frame.
        internal static SignalOptics34 Build(SceneryMesh m,Transform root,TrackPose pose,Material body,
            Palette palette,List<Mesh> meshes,float upper,float lower,bool distant,Aspect? fixedAspect=null,SosnovayaPack37 pack=null,bool yard=false)
        {
            if(pack!=null){
                // Native source is svetofor_4.blend: two distinct original shields. All four centres relative to its unchanged footing.
                float y=yard?1.066f:0f;
                var mast=new TrackPose(pose.Position+pose.Rotation*new Vector3(X,y,0),pose.Rotation);var native=pack.Place(root,mast,true);
                var model=new SignalOptics34(Lit(root,pose,5.76f+y,Aspect.Clear,palette,meshes,true),Lit(root,pose,6.12f+y,Aspect.Caution,palette,meshes,true),Lit(root,pose,5.12f+y,Aspect.Stop,palette,meshes,true)){yardOnly37=yard,originalLenses37=native,source37=pack};
                model.white37=Lit(root,pose,4.76f+y,(Aspect)3,palette,meshes,true);return model;
            }
            float restrictive=distant?(upper+lower)*.5f:lower;
            m.Frame(pose);
            m.Box(X,.02f,0,.53f,1.56f,.59f,Paint(0x838579));
            float top=upper+.36f;
            m.Box(X,top*.5f-.25f,0,.22f,top+.5f,.22f,Paint(0xD6D5CD,Steel));
            m.Box(X,(upper+restrictive)*.5f,-.15f,.80f,upper-restrictive+.72f,.28f,Paint(0x232527));
            Socket(m,upper);Socket(m,restrictive);if(distant)Socket(m,lower);
            m.Flush(root,"Signal mast, bezels and hoods",body);
            var g=fixedAspect==null||fixedAspect==Aspect.Clear?Lit(root,pose,upper,Aspect.Clear,palette,meshes):null;
            var w=fixedAspect==null||fixedAspect==Aspect.Stop?Lit(root,pose,restrictive,distant?Aspect.Caution:Aspect.Stop,palette,meshes):null;
            return new SignalOptics34(g,distant?w:null,distant?Lit(root,pose,lower,Aspect.Stop,palette,meshes):w);
        }

        static Vector3 Ring(SceneryMesh m,float y,float a,float radius,float z)
            =>m.Point(X+Mathf.Sin(a)*radius,y+Mathf.Cos(a)*radius,z);

        static void Socket(SceneryMesh m,float y)
        {
            var rim=Paint(0x3E4545,Steel);var glass=Paint(0x111618,Matte);
            Vector3 centre=m.Point(X,y,LensZ+.007f);
            for(int i=0;i<Segments;i++)
            {
                float a=i*Mathf.PI*2/Segments,b=(i+1)*Mathf.PI*2/Segments;
                var p=Ring(m,y,a,Radius,LensZ+.007f);var q=Ring(m,y,b,Radius,LensZ+.007f);
                m.Triangle(centre,p,q,glass);
                m.Face(p,Ring(m,y,a,.291f,-.35f),Ring(m,y,b,.291f,-.35f),q,rim);
            }
            // Upper curved visor behind the actual optical plane. Open below;
            // it doesn't occult the axis and doesn't create a horizontal slit.
            var hood=Paint(0x252A2B,Steel);
            for(int i=0;i<16;i++)
            {
                float a=-Mathf.PI*.5f+i*Mathf.PI/16,b=a+Mathf.PI/16;
                var p=Ring(m,y,a,.315f,-.34f);var q=Ring(m,y,b,.315f,-.34f);
                var r=Ring(m,y,a,.315f,-.53f);var t=Ring(m,y,b,.315f,-.53f);
                m.Face(p,r,t,q,hood);m.Face(q,t,r,p,hood);
            }
        }

        internal static MeshRenderer Lit(Transform root,TrackPose pose,float y,Aspect a,Palette palette,List<Mesh> meshes,bool small=false)
        {
            var o=new GameObject("Lens",typeof(MeshFilter),typeof(MeshRenderer));
            o.transform.SetParent(root,false);
            o.transform.SetPositionAndRotation(pose.Position+pose.Rotation*new Vector3(X,y,small?-.327f:LensZ),pose.Rotation);
            if(small)o.transform.localScale=new Vector3(.454f,.454f,1);
            var v=new Vector3[Segments+1];var uv=new Vector2[Segments+1];var ix=new int[Segments*3];
            uv[0]=new Vector2(.5f,.5f);
            for(int i=0;i<Segments;i++)
            {
                float f=2*Mathf.PI*i/Segments;
                var p=new Vector2(Mathf.Sin(f),Mathf.Cos(f));
                v[i+1]=new Vector3(p.x*Radius,p.y*Radius,0);uv[i+1]=new Vector2(p.x*.5f+.5f,p.y*.5f+.5f);
                ix[i*3]=0;ix[i*3+1]=i+1;ix[i*3+2]=(i+1)%Segments+1;
            }
            var mesh=new Mesh{name="Signal aperture "+a,vertices=v,uv=uv,triangles=ix};
            var normals=new List<Vector3>(v.Length);var colours=new List<Color32>(v.Length);
            for(int i=0;i<v.Length;i++){normals.Add(Vector3.back);colours.Add(Palette.Pigment(a));}
            mesh.SetNormals(normals);mesh.SetColors(colours);
            // Bounds include the capped optical enlargement so Unity frustum
            // culling remains conservative, without enlarging physical near mesh.
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(small?15f:6.6f,small?15f:6.6f,.06f));
            meshes.Add(mesh);mesh.UploadMeshData(true);
            o.GetComponent<MeshFilter>().sharedMesh=mesh;
            var mr=o.GetComponent<MeshRenderer>();mr.sharedMaterial=palette.For(a);
            mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;mr.enabled=false;
            return mr;
        }
    }
}
