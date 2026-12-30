using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim
{
    // One dynamic mesh for the entire train. Glows follow the wire contact,
    // detached hot particles travel in world space with a fraction of shoe speed.
    internal sealed class ContactArcs40
    {
        const int Shoes=6, Capacity=64, Quads=Capacity+Shoes*2;
        struct Particle { internal Vector3 Position,Velocity; internal float Life,Duration,Radius; internal int Shoe; }
        readonly Particle[] particles=new Particle[Capacity];
        readonly float[] atLimit=new float[Shoes],previous=new float[Shoes],flare=new float[Shoes];
        readonly Vector3[] positions=new Vector3[Quads*4];
        readonly Color32[] colors=new Color32[Quads*4];
        readonly int[] indices=new int[Quads*6];
        readonly System.Random random=new System.Random(1408);
        Mesh mesh;
        MeshRenderer display;
        Material material;
        int cursor,count,contacts,seen,armed;
        float rainDelay;
        bool raining,rainTick;
        float dt;
        bool detailed;
        Transform camera;
        internal ContactArcs40()
        {
            var shader=Resources.Load<Shader>("ContactArc40");
            if(!shader||!shader.isSupported)return;
            var go=new GameObject("Токоприёмники • искры");
            material=new Material(shader);
            mesh=new Mesh{name="Дуги и искры"};mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            display=go.AddComponent<MeshRenderer>();display.enabled=false;
            display.sharedMaterial=material;display.receiveShadows=false;display.shadowCastingMode=ShadowCastingMode.Off;
            var uv=new Vector2[positions.Length];
            for(int i=0;i<Quads;i++){
                int v=4*i,j=i*6;
                uv[v]=new Vector2(-1,-1);uv[v+1]=new Vector2(-1,1);
                uv[v+2]=new Vector2(1,1);uv[v+3]=new Vector2(1,-1);
                indices[j]=indices[j+5]=v;indices[j+1]=v+1;
                indices[j+2]=indices[j+3]=v+2;indices[j+4]=v+3;
            }
            mesh.vertices=positions;mesh.uv=uv;
        }
        internal void Clear()
        {
            if(display)display.enabled=false;
            System.Array.Clear(particles,0,Capacity);
            System.Array.Clear(flare,0,Shoes);
            System.Array.Clear(atLimit,0,Shoes);seen=armed=0;rainDelay=0;
        }
        internal void Dispose()
        {
            if(display)Object.Destroy(display.gameObject);
            if(material)Object.Destroy(material);
            if(mesh)Object.Destroy(mesh);
        }
        internal void Begin(Transform view,bool high,bool rain)
        {
            camera=view;detailed=high;dt=Mathf.Min(Time.deltaTime,.08f);
            count=contacts=0;
            raining=rain;rainTick=false;
            if(!rain)rainDelay=0;
            else if(rainDelay<=0)rainDelay=R(9,24);
        }
        float R(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
        void Quad(Vector3 p,Vector3 u,Vector3 v,Color tint)
        {
            int k=count++*4;
            positions[k]=p-u-v;positions[k+1]=p-u+v;
            positions[k+2]=p+u+v;positions[k+3]=p+u-v;
            colors[k]=colors[k+1]=colors[k+2]=colors[k+3]=tint;
        }
        internal void Shoe(int id,Vector3 point,Vector3 velocity,float travel,bool touching)
        {
            // Arm only on observed upward travel. A loaded game, changing LOD
            // or regaining the wire with a raised shoe cannot trigger a lift arc.
            int bit=1<<id;
            if((seen&bit)!=0){
                if(travel<previous[id])armed&=~bit;
                else if(travel>previous[id]&&previous[id]<.985f)armed|=bit;
            }
            seen|=bit;previous[id]=travel;
            bool strike=touching&&(armed&bit)!=0;
            // Render interpolation can reach the limit one frame before the
            // simulation reports contact. Keep a short grace period for that edge.
            if(travel<1)atLimit[id]=0;else atLimit[id]+=dt;
            if(touching||atLimit[id]>.22f)armed&=~bit;
            float distance=(camera.position-point).magnitude;
            if(!display || !touching || distance>(detailed?250:145)){
                flare[id]=0;return;
            }
            contacts|=bit;
            // One rain timer for the entire consist, independent of shoe count.
            if(raining&&velocity.sqrMagnitude>.01f&&!rainTick){
                rainTick=true;
                rainDelay-=dt;
                if(rainDelay<=0)strike=true;
            }
            if(strike){
                if(raining)rainDelay=R(9,24);
                flare[id]=.145f;
                int n=detailed?14:9;
                for(int i=0;i<n;i++){
                    float life=R(.18f,.43f);
                    particles[cursor]=new Particle{
                        Position=point,Life=life,Duration=life,Shoe=id,Radius=R(.019f,.044f),
                        Velocity=velocity*R(.12f,.58f)+new Vector3(R(-4,4),R(-1.6f,2.7f),R(-4,4))
                    };
                    cursor=(cursor+1)%Capacity;
                }
            }
            if(flare[id]<=0)return;
            float f=flare[id]/.145f;
            float size=Mathf.Max(.47f,distance*.007f)*(.76f+.24f*f);
            Quad(point,camera.right*size,camera.up*size,new Color(.12f,.36f,1,.34f*f));
            Quad(point,camera.right*size*.61f,camera.up*size*.22f,new Color(.79f,.95f,1,f));
            flare[id]-=dt;
        }
        internal void Loco(int id,Vl85Rig35 rig,float speed,float travelA,float travelB,bool a,bool b)
        {
            Vector3 v=rig.Body.forward*speed;
            Shoe(id,rig.PointA,v,travelA,a&&rig.ContactA);
            Shoe(id+1,rig.PointB,v,travelB,b&&rig.ContactB);
        }
        internal void Passenger(RollingStock stock,float speed,float travel,bool contact)
        {
            Shoe(0,stock.ContactPoint40,stock.CoachBody(0).forward*speed,travel,contact&&stock.WireTouch40);
        }
        internal void End()
        {
            if(!display)return;
            for(int i=0;i<Capacity;i++){
                ref Particle p=ref particles[i];
                if(p.Life<=0)continue;
                if((contacts&(1<<p.Shoe))==0){p.Life=0;continue;}
                float f=p.Life/p.Duration;
                p.Velocity.y-=12*dt;p.Position+=p.Velocity*dt;
                Vector3 side=Vector3.Cross(camera.forward,p.Velocity).normalized;
                float scale=Mathf.Max(1,(p.Position-camera.position).magnitude*.027f);
                Quad(p.Position,p.Velocity*.024f+camera.up*.018f,side*(p.Radius*scale),
                    new Color(1,.36f+.54f*f,.05f+.48f*f,f));
                p.Life-=dt;
            }
            display.enabled=count>0;
            if(count==0)return;
            mesh.vertices=positions;mesh.colors32=colors;
            mesh.SetIndices(indices,0,6*count,MeshTopology.Triangles,0,false);
            mesh.bounds=new Bounds(camera.position,Vector3.one*540);
        }
    }

    public sealed partial class NorthLine
    {
        ContactArcs40 arcs;
        internal ContactArcs40 StartArcs40(bool running)
        {
            if(!running){StopArcs40();return null;}
            if(arcs==null)arcs=new ContactArcs40();
            arcs.Begin(eye.transform,Ultra&&RenderPressure==0,Conditions.Sky==WeatherKind.Rain&&CabPrecip39>.05f);return arcs;
        }
        internal void StopArcs40(){arcs?.Clear();}
    }
    public sealed partial class RollingStock
    {
        internal Vector3 ContactPoint40=>collector35!=null?collector35.ContactPoint:Vector3.zero;
        internal bool WireTouch40=>collector35!=null&&collector35.Touching;
    }
}
