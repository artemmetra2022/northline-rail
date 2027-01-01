using System;
using UnityEngine;
namespace RailSim {
    internal static class SortTrack78 {
        internal static TrackPose Pose(RailRoute main,float s,int road){
            var p=main.At(s);
            return new TrackPose(p.Position+p.Rotation*(Vector3.right*SortPlan78.X(s,road)),
                p.Rotation*Quaternion.Euler(0,Mathf.Atan(SortPlan78.Slope(s,road))*Mathf.Rad2Deg,0));
        }
    }
    internal sealed partial class FleetHost35 {
        readonly Func<float,TrackPose>[] sortPath78=new Func<float,TrackPose>[SortPlan78.Count+1];
        int lastCamera78;
        void Build78(){
            var job=Run.Sort78;
            for(int i=1;i<=SortPlan78.Count;i++){
                int lane=i;
                sortPath78[lane]=arc=>SortTrack78.Pose(rail,SortPlan78.Chain(lane,arc),lane);
            }
            // Models persist when the consist breaks up or is re-marshalled.
            hauledVL=new Vl85Rig35[job.Cars.Length];hauledEP=new RollingStock[job.Cars.Length];
            coaches=Array.Empty<DoubleDeckRig35>();
            cargo=new FreightRig35[job.Cars.Length];
            for(int j=0;j<cargo.Length;j++){
                var car=job.Cars[j];
                var rig=cargo[j]=new FreightRig35(scene,FleetProfile36.Model(car.Code));
                rig.Body.name="Озёрная-Сорт. "+car.Serial;
            }
            Rebind77();
            link77=scene.gameObject.AddComponent<AudioSource>();
            link77.playOnAwake=false;link77.loop=false;link77.spatialBlend=0;
            world.Sorting78=job;
        }
        void Clear78(){
            if(world)world.Sorting78=null;
            lastCamera78=0;
        }
        partial void SortSync78(bool couple){
            if(lastCamera78!=Run.Sort78.Camera){lastCamera78=Run.Sort78.Camera;yaw=pitch=0;}
            if(displayed77!=Run.Formation){Rebind77();SnapPrevious();}
            if(couple&&link77&&Owner.Sound){
                link77.pitch=Run.Sort78.Count>0?.84f:1.12f;
                link77.PlayOneShot(CabFeel76.ReadyLink78(),.9f);
            }
        }
        void Present78(float s,Vector3 pos,bool ultra){
            var q=Run.Sort78;
            float arc=SortPlan78.Arc(q.Lane,s);
            tem.Present(sortPath78[q.Lane],arc,Run,pos,false,!Owner.Conditions.HeadOff,false,
                Page==FleetPage35.Driving,Owner.Sound);
            for(int i=0;i<q.Cars.Length;i++){
                float at=q.Centre(i,arc);
                cargo[i].Present(sortPath78[q.Track(i)],at,at,pos,ultra,q.Cars[i].Code=='C');
            }
        }
        float Focus78(float s){
            var q=Run.Sort78;
            if(q.Camera==1)return SortPlan78.Centre;
            float arc=SortPlan78.Arc(q.Lane,s);
            float offset=q.Camera==2?q.Travel<0?-Run.LeadLength*.5f:Run.LeadLength*.5f+q.Attached:q.Attached*.48f;
            return SortPlan78.Chain(q.Lane,arc+offset);
        }
        void SortCam78(float s){
            var q=Run.Sort78;
            bool inspect=q.Camera==2,park=q.Camera==1;
            float d=park?194:inspect?4.8f:Mathf.Max(47,ConsistLength*1.06f);
            var a=SortTrack78.Pose(rail,Focus78(s),park?7:q.Lane);
            var focus=a.Position+a.Rotation*Vector3.up*(inspect?1:1.7f);
            float el=inspect?Mathf.Clamp(9+pitch,0,50):Mathf.Clamp((park?55:25)+pitch,10,79);
            var angle=a.Rotation*Quaternion.Euler(el,(park?126:inspect?90:65)+yaw,0);
            eye.nearClipPlane=inspect?.04f:.16f;eye.fieldOfView=park?58:47;
            eye.transform.SetPositionAndRotation(focus-angle*Vector3.forward*d,angle);
        }
    }
}
