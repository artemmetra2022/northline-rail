using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim
{
    // Eight fixed actors, eight low-profile retractable footbridges, three shared
    // appearances. No per-frame instantiation, raycasting or crowd pathfinding.
    public sealed partial class PlatformPassengers:MonoBehaviour
    {
        // Original passenger movement sampler is retained; new appearances do not alter any train state.
        static readonly int Fade=Shader.PropertyToID("_Fade"),Blend=Shader.PropertyToID("_Blend"),Gait=Shader.PropertyToID("_Gait");
        readonly PassengerAssets[] assets=new PassengerAssets[20];
        sealed class Rider
        {
            internal Transform Anchor;internal MeshFilter Mesh;internal MeshRenderer Renderer;
            internal readonly MaterialPropertyBlock Props=new MaterialPropertyBlock();
            internal float S=float.NaN,X=float.NaN,Y=float.NaN,Heading=float.NaN,Scale=float.NaN;
            internal int Look=-1,Level=-1,Frame=-1;internal float Alpha=-1,Fraction=-1,Gait=-1;
        }
        readonly Rider[] riders=new Rider[PassengerFlow.Slots];readonly Transform[] bridge=new Transform[8];
        PressureBlend detailPressure;PassengerContacts contacts;RailRoute route;RollingStock train;float idleClock;Mesh plateMesh;Material plateMat;float previousPlate=-1;
        internal void Initialize(RailRoute alignment,RollingStock stock)
        {
            route=alignment;train=stock;var shader=Resources.Load<Shader>("Environment39/Crowd39");
            for(int i=0;i<assets.Length;i++)assets[i]=new PassengerAssets(i,shader);
            for(int i=0;i<riders.Length;i++)
            {
                var o=new GameObject("Passenger "+(i+1),typeof(MeshFilter),typeof(MeshRenderer));o.transform.SetParent(transform,false);
                var a=new Rider{Anchor=o.transform,Mesh=o.GetComponent<MeshFilter>(),Renderer=o.GetComponent<MeshRenderer>()};
                a.Renderer.shadowCastingMode=ShadowCastingMode.Off;a.Renderer.receiveShadows=true;o.SetActive(false);riders[i]=a;
            }
            contacts=new PassengerContacts(transform);
            plateMesh=PlateMesh();plateMat=Art.Surface("Boarding plates",new Color(.49f,.51f,.46f),.42f,.29f);
            for(int i=0;i<8;i++)
            {
                var o=new GameObject("Boarding plate "+i,typeof(MeshFilter),typeof(MeshRenderer));
                var tr=o.transform;tr.SetParent(stock.CoachBody(i/2+1),false);
                tr.localPosition=new Vector3(1.302f,PassengerFlow.Floor,i%2==0?PassengerFlow.DoorZ:-PassengerFlow.DoorZ);
                o.GetComponent<MeshFilter>().sharedMesh=plateMesh;var rend=o.GetComponent<MeshRenderer>();rend.sharedMaterial=plateMat;rend.shadowCastingMode=ShadowCastingMode.Off;
                o.SetActive(false);bridge[i]=tr;
            }
        }
        static Mesh PlateMesh()
        {
            const float dx=.747f,dy=-.198f,z=.374f,th=.032f;
            var p=new[]{new Vector3(0,0,-z),new Vector3(0,0,z),new Vector3(dx,dy,z),new Vector3(dx,dy,-z),
                new Vector3(0,-th,-z),new Vector3(0,-th,z),new Vector3(dx,dy-th,z),new Vector3(dx,dy-th,-z)};
            var m=new Mesh{name="Telescopic bridge top and edge"};m.vertices=p;m.triangles=new[]{0,1,2,0,2,3,7,6,5,7,5,4,0,3,7,0,7,4,1,5,6,1,6,2,2,6,7,2,7,3,0,4,5,0,5,1};m.RecalculateNormals();m.RecalculateBounds();m.UploadMeshData(true);return m;
        }
        bool zoneCleared;
        RailRoute shownRoute;
        internal void Present(Trip t,float trainCentre,float travel,float substep,Vector3 eye,bool ultra,float visualSeconds=0,int pressure=0)
            =>PresentAt(t,trainCentre,travel,substep,eye,ultra,visualSeconds,pressure,route,PassengerFlow.Nearest(t,trainCentre),0);
        internal void PresentAt(Trip t,float trainCentre,float travel,float substep,Vector3 eye,bool ultra,float visualSeconds,int pressure,
            RailRoute route,PlatformStop station,float shift)
        {
            // Two edited stations can share every local pose but not their
            // world-space alignment. Invalidate positions without rebuilding actors.
            bool realign=route!=shownRoute;
            shownRoute=route;
            // Cosmetic breathing continues during terminal dwell, but not under the pause overlay.
            idleClock=(idleClock+Mathf.Clamp(visualSeconds,0,.1f))%1500f;
            float ext=t.State==RunState.Boarding && t.Stopped?PassengerFlow.Plate(travel):0;
            if(ext!=previousPlate)
            {
                for(int i=0;i<bridge.Length;i++)
                {
                    var b=bridge[i];bool on=ext>.002f;if(b.gameObject.activeSelf!=on)b.gameObject.SetActive(on);
                    if(on)b.localScale=new Vector3(ext,ext,1);
                }
                previousPlate=ext;
            }
            float zone=station==PlatformStop.None?0:PassengerFlow.Clamp((374-Mathf.Abs(trainCentre-shift-CapePlan.MarkOf(station)))/58f);
            float activePressure=detailPressure.Update(pressure,ultra,Time.unscaledTime);
            if(zone<=0 && zoneCleared)return;
            zoneCleared=zone<=0;
            contacts.Begin();
            for(int i=0;i<riders.Length;i++)
            {
                var obj=riders[i];if(zone<=0){Hide(obj);contacts.Drop(i);continue;}
                var p=PassengerFlow.Sample(t,station,i,trainCentre-shift,substep);p.S+=shift;
                if(!p.Active){Hide(obj);contacts.Drop(i);continue;}
                var basis=route.At(p.S);
                var position=basis.Position+basis.Rotation*new Vector3(p.X,p.Y,0);var rotation=basis.Rotation;
                if(i<PassengerFlow.Actors && p.X<2.02f)
                {
                    var body=train.CoachBody(p.Coach);float localZ=(p.Rear?-PassengerFlow.DoorZ:PassengerFlow.DoorZ)+
                        (p.S-(trainCentre-PassengerFlow.DoorBehind(p.Coach,p.Rear)));
                    var onCar=body.position+body.rotation*new Vector3(p.X,p.Y,localZ);
                    float k=PassengerFlow.Clamp((2.02f-p.X)/.72f);position=Vector3.Lerp(position,onCar,k);
                    rotation=Quaternion.Lerp(rotation,body.rotation,k);
                }
                float dist=(eye-position).magnitude,alpha=zone*PassengerFlow.Alpha(dist,ultra);
                if(alpha<=.002f){Hide(obj);contacts.Drop(i);continue;}
                if(p.X>=2.31f && dist<58f)contacts.Put(i,basis.Position+basis.Rotation*new Vector3(p.X,1.076f,0),basis.Rotation,
                    alpha*PassengerFlow.Clamp((58-dist)/12f)*PassengerFlow.Clamp((p.X-2.31f)/.35f));else contacts.Drop(i);
                int look39=(i*7+(int)station*11+p.Look)%assets.Length;var skin=assets[look39];int lod=VisualPlan.PassengerDetail(dist,obj.Level,ultra,activePressure);
                bool walk=p.Walk>0;int count=walk?skin.Walk[lod]:skin.Idle[lod];
                float ph=walk?p.Walk/1.26f:(idleClock+i*.81f+(int)station*.37f)/5f;float cycle=(ph-Mathf.Floor(ph))*count;
                int frame=Mathf.Min((int)cycle,count-1);float fraction=cycle-frame;
                if(walk)frame+=skin.Idle[lod];float gait=walk?p.Strength:1f;
                bool changed39=obj.Look!=look39||obj.Frame!=frame||obj.Level!=lod;if(obj.Look!=look39){obj.Renderer.sharedMaterial=skin.Skin;obj.Frame=-1;obj.Look=look39;}
                if(obj.Frame!=frame || obj.Level!=lod){obj.Mesh.sharedMesh=skin.Clips[lod][frame];obj.Frame=frame;obj.Level=lod;}
                if(changed39||Mathf.Abs(alpha-obj.Alpha)>.002f || Mathf.Abs(fraction-obj.Fraction)>.002f || Mathf.Abs(gait-obj.Gait)>.002f)
                {skin.Pose39(obj.Props,fraction,walk,gait,lod);obj.Props.SetFloat(Fade,alpha);obj.Props.SetFloat(Blend,fraction);obj.Props.SetFloat(Gait,gait);obj.Renderer.SetPropertyBlock(obj.Props);obj.Alpha=alpha;obj.Fraction=fraction;obj.Gait=gait;}
                if(realign || obj.S!=p.S || obj.X!=p.X || obj.Y!=p.Y || obj.Heading!=p.Yaw || !obj.Anchor.gameObject.activeSelf)
                {obj.Anchor.SetPositionAndRotation(position,rotation*Quaternion.Euler(0,p.Yaw,0));obj.S=p.S;obj.X=p.X;obj.Y=p.Y;obj.Heading=p.Yaw;}
                if(obj.Scale!=p.Scale){obj.Anchor.localScale=Vector3.one*p.Scale;obj.Scale=p.Scale;}
                if(!obj.Anchor.gameObject.activeSelf)obj.Anchor.gameObject.SetActive(true);
            }
            contacts.End(station==PlatformStop.None?eye:route.At(CapePlan.MarkOf(station)+shift-60).Position);
        }
        static void Hide(Rider r){if(r.Anchor.gameObject.activeSelf)r.Anchor.gameObject.SetActive(false);}
        internal void OnDestroy(){contacts?.Dispose();foreach(var a in assets)a?.Dispose();if(plateMesh)Destroy(plateMesh);}
    }
}
