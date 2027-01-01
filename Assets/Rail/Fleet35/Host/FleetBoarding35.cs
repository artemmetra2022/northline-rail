using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim
{
    // Paired, staggered actors at each vestibule reuse the legacy GPU-resident CC0 passenger meshes/materials. No duplicate skin imports.
    internal sealed class FleetBoarding35 : IDisposable
    {
        readonly EdRig301 ed;
        readonly Consist41 plan;
        Transform Body(int i)=>ed==null?cars[i].Body:ed.Coach(i/2);
        Vector3 Threshold(int i)=>ed==null?cars[i].ThresholdLocal:
            new Vector3(1.574f,Ed301.Floor,Ed301.Vestibule72(i,plan.Count));
        readonly DoubleDeckRig35[] cars;readonly RailRoute rail;readonly PassengerAssets[] skin;
        readonly int[] slots;readonly FleetSpacing35 spacing;readonly Transform root;readonly Material plateMaterial;readonly Rider[] people;readonly Bridge[] bridges;
        static readonly int Fade=Shader.PropertyToID("_Fade"),Blend=Shader.PropertyToID("_Blend"),Gait=Shader.PropertyToID("_Gait");
        sealed class Rider {internal Transform point;internal MeshFilter filter;internal MeshRenderer rend;internal MaterialPropertyBlock block=new MaterialPropertyBlock();internal int frame=-1,level=-1;}
        sealed class Bridge {internal Transform root;internal Mesh mesh;internal Vector3[] p=new Vector3[8];internal Vector3 last=Vector3.one*999;internal float ext=-1;}
        static readonly int[] Faces={0,1,2,0,2,3,7,6,5,7,5,4,0,3,7,0,7,4,1,5,6,1,6,2,2,6,7,2,7,3,0,4,5,0,5,1};
        static readonly Vector3[] Up={Vector3.up,Vector3.up,Vector3.up,Vector3.up,Vector3.down,Vector3.down,Vector3.down,Vector3.down};
        internal FleetBoarding35(Transform parent,RailRoute route,DoubleDeckRig35[] units,PassengerAssets[] skins,FleetSpacing35 arrangement,int[] coachSlots=null,EdRig301 electric=null,Consist41 layout=null)
        {
            slots=coachSlots;rail=route;cars=units;ed=electric;plan=layout;
            int count=ed==null?cars.Length:2*(plan.Count+1);
            people=new Rider[count*2];bridges=new Bridge[count];skin=skins;spacing=arrangement;
            root=new GameObject(ed==null?"Обмен пассажиров 709":"Обмен пассажиров ЭД4М").transform;root.SetParent(parent,false);
            plateMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Трап вагона • нескользящая плита",color=new Color(.44f,.47f,.44f)};plateMaterial.SetFloat("_Metallic",.13f);plateMaterial.SetFloat("_Smoothness",.24f);
            for(int i=0;i<bridges.Length;i++){
                var go=new GameObject("Выдвижной мостик "+(i+1),typeof(MeshFilter),typeof(MeshRenderer));var b=new Bridge{root=go.transform,mesh=new Mesh{name="Порог вагона "+i}};bridges[i]=b;
                go.transform.SetParent(Body(i),false);b.mesh.MarkDynamic();b.mesh.vertices=b.p;b.mesh.triangles=Faces;b.mesh.normals=Up;
                go.GetComponent<MeshFilter>().sharedMesh=b.mesh;go.GetComponent<MeshRenderer>().sharedMaterial=plateMaterial;go.SetActive(false);
            }
            for(int i=0;i<people.Length;i++){
                var go=new GameObject("Пассажир "+(i+1),typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root,false);
                var a=new Rider{point=go.transform,filter=go.GetComponent<MeshFilter>(),rend=go.GetComponent<MeshRenderer>()};people[i]=a;
                a.rend.sharedMaterial=skin[i%skin.Length].Skin;a.rend.shadowCastingMode=ShadowCastingMode.Off;go.SetActive(false);
            }
        }
        static float Ease(float p){p=Mathf.Clamp01(p);return p*p*(3-2*p);}
        static void SetOn(GameObject go,bool on){if(go.activeSelf!=on)go.SetActive(on);}
        // Region [0..1]: inside cabin -> door threshold -> deployed bridge -> clear of doorway.
        internal static Vector3 Path35(float f,Vector3 inside,Vector3 threshold,Vector3 dock,Vector3 waiting){
            f=Mathf.Clamp01(f);if(f<.25f)return Vector3.Lerp(inside,threshold,f/.25f);
            if(f<.51f)return Vector3.Lerp(threshold,dock,(f-.25f)/.26f);
            return Vector3.Lerp(dock,waiting,(f-.51f)/.49f);
        }
        internal static float Crossing35(bool outbound,int slot,float progress){
            float seq=Ease((progress-(slot==0?.02f:.53f))/.45f);
            return outbound?seq:1-seq;
        }
        void Plate(int i,float extend,Vector3 end){
            var b=bridges[i];bool on=extend>.002f;SetOn(b.root.gameObject,on);if(!on){b.ext=-1;return;}
            if(Mathf.Abs(extend-b.ext)<.0002f&&(b.last-end).sqrMagnitude<.00000012f)return;b.ext=extend;b.last=end;
            Vector3 a=Threshold(i);a.x-=.034f;var c=Vector3.Lerp(a,end,extend);const float z=.348f;
            b.p[0]=a+Vector3.back*z;b.p[1]=a+Vector3.forward*z;b.p[2]=c+Vector3.forward*z;b.p[3]=c+Vector3.back*z;
            for(int j=0;j<4;j++)b.p[j+4]=b.p[j]+Vector3.down*.026f;b.mesh.vertices=b.p;b.mesh.RecalculateNormals();b.mesh.RecalculateBounds();
        }
        bool cleared;
        internal void Present(FleetDrive35 run,float nose,float door,Vector3 eye,bool ultra)
        {
            bool serving=run.Phase==FleetPhase35.Start||run.Phase==FleetPhase35.Stop||run.Phase==FleetPhase35.Final;
            float ext=serving&&run.Stopped?Ease((door-.78f)/.22f):0f;
            bool nearby=Mathf.Abs(run.DistanceToTarget)<135f;
            if(!nearby && ext<=.002f){
                if(!cleared){
                    for(int i=0;i<bridges.Length;i++)Plate(i,0,Vector3.zero);
                    foreach(var actor in people)SetOn(actor.point.gameObject,false);
                    cleared=true;
                }
                return;
            }
            cleared=false;
            bool mayCross=ed==null||Ed301.Crossing72(run.Stopped,run.Doors,door,serving);
            for(int car=0;car<bridges.Length;car++){
                var body=Body(car);
                var local=Threshold(car);
                float offset=ed==null?-spacing.DoorChain(0,slots==null?car:slots[car],cars[car].DoorZ):Ed301.DoorOffset72(plan,car)+run.Stretch76(car/2-1);
                if(ed!=null&&!Ed301.OnDeck72((serving?nose:run.Target)-offset,run.Target)){
                    Plate(car,0,Vector3.zero);
                    SetOn(people[2*car].point.gameObject,false);SetOn(people[2*car+1].point.gameObject,false);
                    continue;
                }
                var stop=rail.At(run.Target-offset);var railAtDoor=rail.At(nose-offset);
                var threshold=body.TransformPoint(local);
                var dock=railAtDoor.Position+railAtDoor.Rotation*new Vector3(2.07f,PassengerFlow.Deck,0);
                Plate(car,ext,body.InverseTransformPoint(dock));
                // Walk straight across the seam. Start the lateral turn only when
                // entirely on the platform, including on the curved Grove approach.
                float stagger=ed==null?0:((car*17)%7)*.011f;

                for(int slot=0;slot<2;slot++){
                    int i=car*2+slot;var a=people[i];bool first=run.StopIndex==0,last=run.StopIndex==run.StopCount-1;
                    bool outbound=last||(!first&&slot==0);
                    var waiting=stop.Position+stop.Rotation*new Vector3(3.12f+.20f*slot,PassengerFlow.Deck,slot==0?-.64f:.66f);
                    var inside=body.TransformPoint(local+Vector3.left*.82f);
                    float progress=run.Doors==FleetDoor35.Closing?1:run.Doors==FleetDoor35.Open?run.ServiceProgress:0;
                    float f=Crossing35(outbound,slot,(progress-stagger)/(1-stagger));
                    // No crossing on a half-extended plate; choose the appropriate side while doors move.
                    if(!mayCross||ext<.998f)f=progress>=.999f?(outbound?1:0):(outbound?0:1);
                    bool moving=mayCross&&run.Doors==FleetDoor35.Open&&f>.015f&&f<.985f;
                    Vector3 pos=f>=.999f?waiting:Path35(f,inside,threshold,dock,waiting);
                    bool visible=nearby&&f>.009f&&(pos-eye).sqrMagnitude<(ultra?145*145:85*85);
                    SetOn(a.point.gameObject,visible);if(!visible)continue;
                    Vector3 d=ed==null?waiting-threshold:f<.51f?dock-threshold:waiting-dock;d.y=0;if(!outbound)d=-d;
                    a.point.SetPositionAndRotation(pos,Quaternion.LookRotation(d.sqrMagnitude>.0001f?d:Vector3.forward,stop.Rotation*Vector3.up));
                    var s=skin[i%skin.Length];int lod=(pos-eye).sqrMagnitude>(ultra?38*38:26*26)?1:0;
                    int count=moving?s.Walk[lod]:s.Idle[lod];float time=moving?(outbound?f:1-f)*2.12f:(run.Elapsed+i*.42f)/5f;
                    float cycle=(time-Mathf.Floor(time))*count;int k=Mathf.Clamp((int)cycle,0,count-1);float fract=cycle-k;
                    if(moving)k+=s.Idle[lod];if(a.frame!=k||a.level!=lod){a.filter.sharedMesh=s.Clips[lod][k];a.frame=k;a.level=lod;}
                    s.Pose39(a.block,fract,moving,moving?.96f:1,lod);a.block.SetFloat(Fade,1);a.block.SetFloat(Blend,fract);a.block.SetFloat(Gait,moving?.96f:1);a.rend.SetPropertyBlock(a.block);
                }
            }
        }
        public void Dispose(){
            foreach(var b in bridges)if(b!=null){if(b.root)UnityEngine.Object.Destroy(b.root.gameObject);if(b.mesh)UnityEngine.Object.Destroy(b.mesh);}
            if(root)UnityEngine.Object.Destroy(root.gameObject);if(plateMaterial)UnityEngine.Object.Destroy(plateMaterial);
        }
    }
}
