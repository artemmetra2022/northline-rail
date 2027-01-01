using System;
using System.Collections.Generic;
using UnityEngine;
namespace RailSim
{
    internal static class VegPlan
    {
        internal const int Start=-350,BaseEnd=3650,CoastEnd=6050,NetworkEnd=Junction45.LandEnd,Chunk=100;
        internal static int End(JourneyId journey,bool network)=>
            network?NetworkEnd:CapePlan.Coastal(journey)?CoastEnd:BaseEnd;

        internal static float East(float d)=>Junction45.East(d);
        internal static bool OpenGround(float d,float x,float r){
            if(!Tunnel49.Clear(d,x,r))return false;
            float east=East(d),heading=Junction45.Heading(d),cs=Mathf.Cos(heading);
            float right=(x-east)*cs,left=(x+east)*cs;
            if(d+r>=Junction45.Toe-10&&d-r<=Junction45.RoadEnd+10&&Mathf.Abs(right)<3.6f+1.05f*r)return false;
            if(d-r<=7260&&Mathf.Abs(left)<3.6f+1.05f*r)return false;
            if(d+r>=Junction45.Yard-10&&d-r<=7260&&left<0&&left> -7.9f-r)return false;
            // Rectangles are expressed in the tangent frame of each platform.
            float tangent=Mathf.Tan(heading);
            float grove=d-left*tangent;
            float stone=d+right*tangent;
            if(grove+r>=6822&&grove-r<=7190&&left> -19-r&&left<34+r)return false;
            if(Junction45.NearSite(stone,r+12)&&right> -26-r&&right<29+r)return false;
            if(stone+r>=8510&&stone-r<=9110&&right> -9-r&&right<0)return false;
            if(stone+r>=9508&&stone-r<=10172&&right> -14.4f-r&&right<0)return false;
            if(stone+r>=7392&&stone-r<=7635&&right> -1-r&&right<28+r)return false;
            return true;
        }
        internal readonly struct Plant
        {
            internal readonly float D,X,Height,Yaw,Width;
            internal readonly int Species;
            internal Plant(float d,float x,float height,float yaw,float width,int species)
            {D=d;X=x;Height=height;Yaw=yaw;Width=width;Species=species;}
            internal bool Shrub=>Species>=5;
        }
        internal static bool Clear(float d,float x,bool shrub,JourneyId journey,bool grass=false,bool network=false)
        {
            if(network && d>5550 && !OpenGround(d,x,grass?.65f:shrub?2f:8f))return false;
            if(SortPlan78.Reserve(d,x))return false;
            if(Mathf.Abs(d-Crossing38.Site)<11&&Mathf.Abs(x)<100)return false;float a=Mathf.Abs(x);bool local=journey==JourneyId.Local703||CapePlan.Coastal(journey);
            if(network&&d>Junction45.Toe){
                float distance=Mathf.Abs(a-East(d))*Mathf.Cos(Junction45.Heading(d));
                if(distance<(grass?4.6f:shrub?7.2f:13f))return false;
            }else if(a<(shrub?7.2f:13f)||a>(grass?320f:295f))return false;
            if(d>=BaseEnd&&!CapePlan.Coastal(journey))return false;
            if(Mathf.Abs(d-128)<(shrub?22:29)&&a<113)return false;
            if(((d>=-230&&d<145)||(d>=2760&&d<3145)||(d>=5205&&d<5455))&&a<(shrub?37:46))return false;
            if(x<0&&d>=550&&d<1000&&a<51)return false;
            // Keep lakeside trees offshore of the rail and permit the dry far bank.
            if(!grass&&x>0&&d>=2270&&d<=2800&&a>9&&a<108)return false;
            if(x<0&&d>=3965&&d<=4010&&a<29)return false;
            if(local&&x>0&&d>=ServicePlan.DeckStart-12&&d<=ServicePlan.DeckEnd+13&&x<27)return false;
            if(journey==JourneyId.Meet707&&x>0&&d>=MeetPlan.LowJoin-30&&d<=MeetPlan.HighJoin+30&&x<MeetPlan.Offset(d)+10)return false;
            if(x>0&&d>4790&&d<5950&&x>14&&!shrub)return false; // only low shore scrub near the inlet
            if((d>=3500&&d<3650&&!CapePlan.Coastal(journey)||!network&&d>=5950)&&a<145)return false;
            return true;
        }
        // Seeded on integer chunk and grid; no density changes or random reseeding on LOD transitions.
        internal static List<Plant> Build(int start,bool network=false,List<Plant> reuse=null)
        {
            var list=reuse??new List<Plant>(180);list.Clear();var rng=new System.Random(unchecked(start*3917+842851));
            float Next()=>(float)rng.NextDouble();
            bool split=network&&start>=Junction45.Toe;
            // Repopulate both outer forest edges and the wooded median. Clip
            // each inner strip at the centre so the two populations never overlap.
            for(int pass=0;pass<(split?2:1);pass++)
            for(int side=-1;side<=1;side+=2)
            {
                for(int band=0;band<3;band++)
                {
                    float first=band==0?14:band==1?65:155, last=band==0?65:band==1?155:295;
                    float step=band==0?9:band==1?12:19;
                    for(float z=0;z<Chunk;z+=step)
                    for(float x=first;x<last;x+=step)
                    {
                        float d=start+z+Next()*Mathf.Min(step,Chunk-z);
                        float a=x+Next()*Mathf.Min(step,last-x);
                        float grove=Mathf.PerlinNoise(11+a*.019f+side*2,22+d*.011f);
                        if(Next()>(band==0?.58f+.35f*grove:band==1?.69f+.24f*grove:.77f+.18f*grove))continue;
                        bool birch=grove>.60f ? Next()<.53f : Next()<.17f;
                        int species=birch?3+rng.Next(2):rng.Next(3);
                        float height=birch?8+9*Next():10+11*Next();
                        if(band==2)height*=1.08f;
                        float width=.78f+.37f*Next();
                        float across=split?East(d)+(pass==0?a:-a):a;
                        if(across>0)list.Add(new Plant(d,across*side,height,Next()*360,width,species));
                    }
                }
                for(int n=0;n<27;n++)
                {
                    float d=start+Next()*Chunk,a=7.4f+Next()*45;
                    if(Mathf.PerlinNoise(71+a*.045f,13+d*.021f)<.32f)continue;
                    float h=.55f+Next()*1.7f,yaw=Next()*360,w=.74f+Next()*.55f;
                    // Reuse existing shrub slots; no new instances or RNG changes to tree locations.
                    int variant=n%5==0||n%5==1?5:n%5==2||n%5==3?6:7;
                    if(variant==6)h=.28f+.24f*(h-.55f)/1.7f;
                    if(variant==7)h=.48f+.46f*(h-.55f)/1.7f;
                    float lateral=split?East(d)+(pass==0?a:-a):a;
                    if(lateral>0)list.Add(new Plant(d,lateral*side,h,yaw,w,variant));
                }
            }
            // Distant low-cost tree groups cover the ridge beyond the dense strips.
            if(split&&East(start+Chunk)>295){
                for(float s=start+4;s<start+Chunk;s+=17)
                for(float x=295-East(s);x<East(s)-295;x+=19)
                    list.Add(new Plant(s,x+Next()*9,10+Next()*10,Next()*360,.90f,rng.Next(5)));
            }
            return list;
        }
        internal static bool FootprintClear(Plant p,JourneyId journey)
        {
            float radius=Envelope(p,Vector3.zero).size.x*.5f;
            if(p.D<Junction45.Toe&&Mathf.Abs(p.X)<radius+5.25f)return false;
            // Keep tool swing, worker body, and adjacent inspection strip free.
            foreach(var site in WorkerSites34.Sites)
                if(Mathf.Abs(p.D-site.S)<radius+3.0f&&Mathf.Abs(p.X-site.X)<radius+2.5f)return false;
            if(journey==JourneyId.Meet707&&p.X>0&&p.D>=MeetPlan.LowJoin-radius-16&&p.D<=MeetPlan.HighJoin+radius+16)
            {
                float east=Mathf.Max(MeetPlan.Offset(p.D),Mathf.Max(MeetPlan.Offset(p.D-radius),MeetPlan.Offset(p.D+radius)));
                if(p.X<east+radius+5.25f)return false;
            }
            return true;
        }
        internal static bool Dry(RailRoute route,Plant p)
        {
            // Centre and cardinal crown footprint. Surface + actual waterline come from rendered triangles.
            float radius=Envelope(p,Vector3.zero).size.x*.5f;
            for(int i=0;i<5;i++)
            {
                float x=p.X+(i==1?radius:i==2?-radius:0),d=p.D+(i==3?radius:i==4?-radius:0);
                bool water=x>12&&((d>=2280&&d<2790&&x<=140)||(d>=4790&&d<5950&&x<=320));
                if(!water)continue;
                if(Countryside.Surface(route,x,d).y<Countryside.Waterline(route,x,d).y+.34f)return false;
            }
            return true;
        }
        internal static Bounds Envelope(Plant p,Vector3 root)
        {
            // Covers all authored near meshes and crossed imposter cards including gust and yaw.
            float radius=p.Height*p.Width*(p.Species==6?1.62f:p.Species==7?1.86f:p.Shrub?1.38f:p.Species==1?.66f:p.Species==3?.60f:.49f);
            return new Bounds(root+Vector3.up*(p.Height*.5f),new Vector3(radius*2,p.Height*1.10f,radius*2));
        }
        internal readonly struct SightRay
        {
            internal readonly Vector3 Eye,Lens;
            internal SightRay(Vector3 eye,Vector3 lens){Eye=eye;Lens=lens;}
        }
        internal static List<SightRay> SightRays(RailRoute route,int chunk,List<SightRay> reuse=null)
        {
            var rays=reuse??new List<SightRay>();rays.Clear();
            foreach(int s in new[]{Line.Departure,Line.Distant,Line.Signal,Line.Exit,CapePlan.Distant,CapePlan.Signal,CapePlan.Exit})
            {
                if(chunk>s+190||chunk+Chunk<s-190)continue;
                var frame=route.At(s);
                foreach(float y in new[]{4.37f,4.91f,5.45f})
                {
                    var lens=frame.Position+frame.Rotation*new Vector3(3.2f,y,-.29f);
                    for(int d=20;d<=180;d+=5)
                    {
                        var eyeFrame=route.At(s-d);
                        var eye=eyeFrame.Position+eyeFrame.Rotation*new Vector3(.75f,3.59f,9.35f);
                        rays.Add(new SightRay(eye,lens));
                    }
                }
            }
            // Reverse signal and guard both look back along the eastward approach.
            foreach(int s in new[]{3550,MeetPlan.LowClear})
            {
                if(chunk>s+190||chunk+Chunk<s-190)continue;
                var frame=s==3550?PassingAlignment.West(route,MeetPlan.Arc(s)):route.At(s);
                if(s!=3550)frame=new TrackPose(frame.Position,frame.Rotation*Quaternion.Euler(0,180,0));
                foreach(float y in s==3550?new[]{5.04f,4.15f}:new[]{1.85f,1.22f})
                {
                    var lens=frame.Position+frame.Rotation*new Vector3(3.2f,y,-.29f);
                    for(int d=20;d<=180;d+=5)
                    {
                        var q=s==3550?PassingAlignment.West(route,MeetPlan.Arc(s+d)):route.At(s+d);
                        if(s!=3550)q=new TrackPose(q.Position,q.Rotation*Quaternion.Euler(0,180,0));
                        rays.Add(new SightRay(q.Position+q.Rotation*new Vector3(.75f,3.59f,9.35f),lens));
                    }
                }
            }
            return rays;
        }
        static bool Axis(float eye,float delta,float min,float max,ref float a,ref float b)
        {
            if(Mathf.Abs(delta)<.00001f)return eye>=min&&eye<=max;
            float t=(min-eye)/delta,u=(max-eye)/delta;
            if(t>u){float q=t;t=u;u=q;}a=Mathf.Max(a,t);b=Mathf.Min(b,u);return a<=b;
        }
        internal static bool Blocks(SightRay r,Bounds box)
        {
            var lo=box.center-box.size*.5f-Vector3.one*.25f;var hi=box.center+box.size*.5f+Vector3.one*.25f;
            var delta=r.Lens-r.Eye;float a=0,b=1;
            return Axis(r.Eye.x,delta.x,lo.x,hi.x,ref a,ref b)&&Axis(r.Eye.y,delta.y,lo.y,hi.y,ref a,ref b)&&Axis(r.Eye.z,delta.z,lo.z,hi.z,ref a,ref b);
        }
        internal static bool SightSafe(Plant p,Vector3 root,List<SightRay> rays)
        {
            var bounds=Envelope(p,root);
            foreach(var r in rays)if(Blocks(r,bounds))return false;
            return true;
        }
        internal static float Near(bool ultra,bool shrub,int pressure)=>
            (shrub?26:ultra?72:48)*(pressure>0?.76f:1f);
        internal static float Mid(bool ultra,bool shrub,int pressure)=>
            (shrub?76:ultra?270:195)*(pressure>1?.75f:1f);
        internal static int Lod(float distance,bool ultra,bool shrub,int pressure)=>
            distance<Near(ultra,shrub,pressure)?0:distance<Mid(ultra,shrub,pressure)?1:2;
    }
}
