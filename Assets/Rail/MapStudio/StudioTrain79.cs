using System;
using UnityEngine;
namespace RailSim {
    // Bridge the immutable editor revision to the actual depot train. This
    // session owns no save slot and never redirects or edits a stock service.
    internal sealed partial class StudioRun : IStudioRoute79 {
        RailRoute alignment79;
        internal RailRoute Path79=>alignment79;
        internal bool Meeting79=>TrackII79!=null&&!Traffic79.Exited&&
            Math.Abs(Vehicle79.Position-Shift79-MeetPlan.FlatChain79(Traffic79.Arc))<425;
        internal bool Holding79=>Traffic79.Began&&!Traffic79.WestProved&&Traffic79.Speed==0&&
            Math.Abs(Traffic79.Arc-MeetPlan.FlatArc79(MeetPlan.WestHold))<.035f;
        internal TrackPose West79(float arc){
            var p=PassingAlignment.At(TrackII79,MeetPlan.FlatChain79(arc));
            return new TrackPose(p.Position,p.Rotation*Quaternion.Euler(0,180,0));
        }
        internal TrackPose OpposingPose79()=>West79(Traffic79.Arc);
        internal FleetDrive35 Vehicle79 {get;private set;}
        internal FleetDrive35 Start79(Consist41 train,RailRoute path,bool automatic,bool reverse=false){
            string error=Map.Problem();
            if(error!=null)throw new ArgumentException(error);
            if(!train.Fits||train.Length+50>Map.Length)
                throw new ArgumentException("Для этого состава нужен более длинный путь.");
            if(reverse&&Map.Loop79>=0)
                throw new ArgumentException("Этот конец пути зарезервирован для встречного №706.");
            alignment79=path;
            held=0;Result=null;
            ResetBlocks79();
            Vehicle79=FleetDrive35.TestRide79(train,this,automatic,reverse);
            return Vehicle79;
        }
        void IStudioRoute79.Stops(out float[] stations,out string[] names){
            stations=new float[Map.Stops];names=new string[stations.Length];names[0]=Map.Origin;
            int k=1;
            for(int i=0;i<ends.Length;i++)if(Map.Sections[i].Station!=""){
                stations[k]=ends[i];names[k++]=Map.Sections[i].Station;
            }
        }
        float IStudioRoute79.Grade(float s)=>Map.Grade(s);
        int IStudioRoute79.Limit(FleetDrive35 r){
            int i=Map.SectionAt(Direction79(r)<0?r.Tail:r.Position);
            var part=Map.Sections[i];
            return part.Signal==StudioSignal.Yellow&&
                (Direction79(r)>0?part.Facing>=0&&r.Front>=SignalAt(i):part.Facing<=0&&r.Tail<=SignalAt(i))?
                    Math.Min(40,part.Speed):part.Speed;
        }
        float IStudioRoute79.Advisory(FleetDrive35 r,out float range,out int limit){
            // Include downstream slow sections and hold posts, using the
            // selected train's front and the stock weather-dependent margin.
            if(Direction79(r)!=r.CabSign39&&!r.Observer39){
                var code=Signal79(r,out float gap);
                range=gap;limit=code==Aspect.Stop?0:code==Aspect.Caution?40:(int)r.MaxKmh;
                return Math.Min(r.MaxKmh,(float)Math.Sqrt(.58f*r.Climate.AdvisoryFactor*Math.Max(0,gap-5)+Math.Pow(limit/3.6f,2))*3.6f);
            }
            int d=r.CabSign39;
            float nose=d<0?r.Tail:r.Front;
            float remaining=r.DistanceToTarget*d;
            float brake=.58f*r.Climate.AdvisoryFactor;
            float cap=brake*Math.Max(0,remaining-1.6f),goal=Math.Max(0,remaining);
            int next=0;
            void Check(float gap,int kmh){
                if(gap<0||gap>=remaining)return;
                float v=Math.Max(0,kmh-3)/3.6f;
                float candidate=v*v+brake*Math.Max(0,gap-4);
                if(candidate<cap){cap=candidate;goal=gap;next=kmh;}
            }
            int section=Map.SectionAt(d<0?r.Tail:r.Position);
            for(int i=section;i>=0&&i<ends.Length;i+=d){
                var span=Map.Sections[i];
                if(i!=section)Check(d>0?ends[i-1]-r.Position:r.Tail-ends[i],span.Speed);
                if(span.Facing*d>=0&&span.Signal==StudioSignal.Yellow)Check((SignalAt(i)-nose)*d,40);
            }
            foreach(var head in blocks79)
                if(!head.Side&&head.Direction==d&&(head.At-nose)*d>0&&head.Section!=End79&&
                    Authority79(head,false)==Aspect.Stop)Check(Math.Max(0,(head.At-nose)*d-18),0);
            range=goal;limit=next;
            return Math.Min(r.MaxKmh,(float)Math.Sqrt(cap)*3.6f);
        }
        string IStudioRoute79.AdvisoryText=>Result??(held>0?"Дождитесь зелёного сигнала":null);
        // Contact with the same 50 m staggered chord that StudioWorld lays.
        // Never consult fixed junctions or the depot wire of a different line.
        public PantographGeometry35.ContactSample Contact(float position,float travel,float half,float shoe){
            var a=alignment79.At(position-half);var b=alignment79.At(position+half);
            var forward=(b.Position-a.Position).normalized;
            var right=Vector3.Cross(a.Rotation*Vector3.up+b.Rotation*Vector3.up,forward).normalized;
            var up=Vector3.Cross(forward,right);var center=(a.Position+b.Position)*.5f;
            Vector3 Wire(int s){
                var p=alignment79.At(s);
                return p.Position+p.Rotation*new Vector3(Catenary.Stagger(s),PantographGeometry35.WireHeight,0);
            }
            int span=Mathf.FloorToInt((position+shoe)/50)*50;
            float miss=float.PositiveInfinity;var found=Vector3.zero;
            for(int s=span-50;s<=span+50;s+=50){
                if(s< -400||s+50>Map.Length+400)continue;
                var start=Wire(s);var axis=Wire(s+50)-start;
                var down=-Vector3.Cross(axis,Vector3.Cross(Vector3.up,axis)).normalized;
                start+=down*PantographGeometry35.WireHalfThickness-center;
                float t=(shoe-Vector3.Dot(start,forward))/Vector3.Dot(axis,forward);
                float clamped=Mathf.Clamp01(t);
                if(Mathf.Abs(t-clamped)<miss){miss=Mathf.Abs(t-clamped);found=start+axis*clamped;}
            }
            return new PantographGeometry35.ContactSample(Vector3.Dot(found,right),Vector3.Dot(found,up),
                PantographGeometry35.Gap(travel),miss<.0002f);
        }
    }
}
