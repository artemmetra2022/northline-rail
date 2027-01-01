using System;
using System.Collections.Generic;
using UnityEngine;
using static RailSim.SceneryMesh;
namespace RailSim
{
    internal static class PassingWay
    {
        internal const int Toe=34;
        static readonly Color32 Top=Paint(0xC0C6C9,TrackFinish71.Crown),Web=Paint(0x6F6B65,TrackFinish71.Upright),Ballast=Paint(0x7F7871,TrackFinish71.Bed),Tie=Paint(0xA39F97,Stone),Dark=Paint(0x515C5D,Steel),Blue=Paint(0x315A66,Steel);
        static Vector3 P(TrackPose s,float x,float y)=>s.Position+s.Rotation*new Vector3(x,y,0);
        static void Strip(SceneryMesh m,TrackPose a,TrackPose b,float la,float ra,float lb,float rb,float y,Color32 c)
        {
            bool aa=ra-la>.00025f,bb=rb-lb>.00025f;if(!aa&&!bb)return;
            var al=P(a,la,y);var ar=P(a,ra,y);var bl=P(b,lb,y);var br=P(b,rb,y);
            if(!aa)m.Triangle(al,bl,br,c);else if(!bb)m.Triangle(al,bl,ar,c);else m.Face(al,bl,br,ar,c);
        }
        static void Side(SceneryMesh m,TrackPose a,TrackPose b,float xa,float xb,float lo,float hi,Color32 c,bool reverse)
        {
            if(reverse)m.Face(P(a,xa,hi),P(b,xb,hi),P(b,xb,lo),P(a,xa,lo),c);
            else m.Face(P(a,xa,lo),P(b,xb,lo),P(b,xb,hi),P(a,xa,hi),c);
        }
        internal static void StationRail37(SceneryMesh m,TrackPose a,TrackPose b,float x)=>Rail(m,a,b,x);
        static void Rail(SceneryMesh m,TrackPose a,TrackPose b,float x)
        {
            float head=Math.Abs(Math.Abs(x)-.798f)<.0001f?.038f:.037f;
            Strip(m,a,b,x-.077f,x+.077f,x-.077f,x+.077f,-.161f,TrackFinish71.Finish(Web,TrackFinish71.Upright));
            Side(m,a,b,x-.010f,x-.010f,-.16f,-.043f,TrackFinish71.Finish(Web,TrackFinish71.Upright),false);Side(m,a,b,x+.010f,x+.010f,-.16f,-.043f,TrackFinish71.Finish(Web,TrackFinish71.Upright),true);
            Strip(m,a,b,x-head,x+head,x-head,x+head,0,Top);
            Side(m,a,b,x-head,x-head,-.04f,0,TrackFinish71.Finish(Web,TrackFinish71.Upright),false);Side(m,a,b,x+head,x+head,-.04f,0,TrackFinish71.Finish(Web,TrackFinish71.Upright),true);
        }
        internal static Vector3 Contact(RailRoute main,float s,float height=6.10f)
        {
            int m=(int)Math.Floor(s/50f)*50;float stagger=m%100==0?.21f:-.21f;
            var old=Vector3.Lerp(P(main.At(m),stagger,height),P(main.At(m+50),-stagger,height),(s-m)/50);
            var own=P(PassingAlignment.At(main,s),.14f*(float)Math.Cos((s-MeetPlan.LowJoin)*Math.PI/50),height);
            return Vector3.Lerp(old,own,Mathf.Clamp01(MeetPlan.Offset(s)/1.50f));
        }
        internal static void Section(SceneryMesh m,RailRoute route,int start,int end)
        {
            for(int s=start;s<end;s+=2)
            {
                int next=Math.Min(s+2,end);float mid=(s+next)*.5f;var a=PassingAlignment.At(route,s);var b=PassingAlignment.At(route,next);
                float da=MeetPlan.Offset(s),db=MeetPlan.Offset(next);
                // Only expose ballast to the right of the existing main bed at the toe.
                Strip(m,a,b,Math.Max(-1.68f,1.63f-da),1.69f,Math.Max(-1.68f,1.63f-db),1.69f,-.253f,TrackFinish71.Finish(Ballast,TrackFinish71.Bed));
                var ba=P(a,1.69f,-.253f);var bb=P(b,1.69f,-.253f);
                m.Face(ba,bb,P(b,2.50f,-.76f),P(a,2.50f,-.76f),TrackFinish71.Finish(Ballast,TrackFinish71.Bed));
                if(Math.Min(da,db)>3.9f)m.Face(P(a,-2.50f,-.76f),P(b,-2.50f,-.76f),P(b,-1.68f,-.253f),P(a,-1.68f,-.253f),TrackFinish71.Finish(Ballast,TrackFinish71.Bed));
                bool movable=mid<MeetPlan.LowJoin+Toe||mid>MeetPlan.HighJoin-Toe;
                if(!movable)
                {
                    Rail(m,a,b,.797f);
                    if(!PassingAlignment.FrogCell(mid))Rail(m,a,b,-.797f);
                }
            }
            // In the turnouts each short original main sleeper gets a matching
            // extension. Once centres separate, independent sleepers follow the siding.
            for(int i=0;i<(end-start)*8/5;i++)
            {
                float s=start+(i+.5f)*.625f,off=MeetPlan.Offset(s);
                if(off<.025f)continue;
                if(off<2.86f){m.Frame(route.At(s));m.Box(1.36f+off*.5f,-.225f,0,off,.106f,.247f,TrackFinish71.Finish(Tie,TrackFinish71.Tie));}
                else{m.Frame(PassingAlignment.At(route,s));m.Box(0,-.224f,0,2.71f,.108f,.25f,TrackFinish71.Finish(Tie,TrackFinish71.Tie));}
            }
            for(int s=start;s<end;s+=50)
            {
                int t=Math.Min(end,s+50);
                var contact=Contact(route,s);
                var next=Contact(route,t);
                Catenary.Wires(m,contact,next);
                // The siding wire grid starts at 3310 m. Sample its actual chord
                // where the main road has its support, every 50 m from zero.
                int d=((s+49)/50)*50;
                if(d>=t||!Catenary.LoopPost(d))continue;
                var road=route.At(d);
                var side=Vector3.Lerp(contact,next,(d-s)/(float)(t-s));
                Catenary.Twin(m,road,-4.65f,MeetPlan.Offset(d)+4.65f,
                    P(road,Catenary.Stagger(d),PantographGeometry35.WireHeight),side);
            }
        }
        static float[] Edges(float s)
        {float m=.797f,b=PassingAlignment.LeftRailX(s);var a=new[]{m-.084f,m-.037f,m+.037f,b-.037f,b+.037f,b+.084f};Array.Sort(a);return a;}
        static bool Cast(float x,float s)
        {
            const float m=.797f;float b=PassingAlignment.LeftRailX(s);
            bool head=Math.Abs(x-m)<=.037f||Math.Abs(x-b)<=.037f;
            return head&&!(x>m-.084f&&x<m-.037f)&&!(x>b+.037f&&x<b+.084f);
        }
        internal static void Crossing(SceneryMesh mesh,RailRoute r,float frog)
        {
            int from=PassingAlignment.FrogStart(frog),to=PassingAlignment.FrogEnd(frog);
            // Union of the main-right and diverging-left heads minus both physical
            // 47 mm flangeways. Sorted lateral intervals retain real wheel paths.
            var cuts=new List<float>{from,to};for(float s=from+.125f;s<to;s+=.125f)cuts.Add(s);
            // Put a station at every exchange in the ordering of the steel/gap edges.
            foreach(float a in new[]{.797f-.084f,.797f-.037f,.797f+.037f})foreach(float b in new[]{-.037f,.037f,.084f})
            {
                float lo=from,hi=to;float d0=PassingAlignment.LeftRailX(lo)+b-a,d1=PassingAlignment.LeftRailX(hi)+b-a;
                if(d0*d1>=0)continue;for(int k=0;k<22;k++){float m=(lo+hi)*.5f;if((PassingAlignment.LeftRailX(m)+b-a)*d0>=0)lo=m;else hi=m;}
                cuts.Add((lo+hi)*.5f);
            }
            cuts.Sort();
            for(int i=1;i<cuts.Count;i++)
            {
                float a=cuts[i-1],b=cuts[i];if(b-a<.00075f)continue;float c=(a+b)*.5f;var ea=Edges(a);var eb=Edges(b);var ec=Edges(c);
                var pa=r.At(a);var pb=r.At(b);
                for(int j=0;j<ec.Length-1;j++)
                {
                    if(ec[j+1]-ec[j]<.00015f||!Cast((ec[j]+ec[j+1])*.5f,c))continue;
                    Strip(mesh,pa,pb,ea[j],ea[j+1],eb[j],eb[j+1],0,Top);
                    Side(mesh,pa,pb,ea[j],eb[j],-.051f,0,Web,false);Side(mesh,pa,pb,ea[j+1],eb[j+1],-.051f,0,Web,true);
                }
            }
            mesh.Frame(r.At(frog));mesh.Box(.797f,-.138f,0,.52f,.044f,to-from,Dark);
            foreach(float z in new[]{-1.6f,1.6f})mesh.Box(-.684f,-.035f,z,.053f,.085f,3.3f,Web);
            mesh.Frame(PassingAlignment.At(r,frog));mesh.Box(.683f,-.035f,0,.05f,.085f,6.4f,Web);
        }
        internal static void Cabinet(SceneryMesh m,RailRoute r,int s)
        {
            m.Frame(r.At(s));m.Box(11.9f,-.22f,0,1.72f,.95f,1.29f,Tie);
            m.Box(11.9f,1.04f,0,1.16f,1.62f,.72f,Blue);m.Box(11.9f,1.90f,0,1.29f,.08f,.86f,Dark);
            m.Box(11.90f,1.10f,-.37f,1.00f,1.34f,.03f,Paint(0x75908E,Steel));
        }
    }
    internal sealed class PointBlades
    {
        readonly Mesh mesh;readonly Vector3[] shut,shift,scratch;float last=-1;
        internal PointBlades(Transform root,RailRoute rail,bool high,Material mat,List<Mesh> owned)
        {
            var v=new List<Vector3>();var move=new List<Vector3>();var ix=new List<int>();var colors=new List<Color32>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 ma,Vector3 mb,Color32 tint)
            {int n=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);move.Add(ma);move.Add(mb);move.Add(mb);move.Add(ma);for(int i=0;i<4;i++)colors.Add(tint);ix.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
            for(int k=1;k<PassingWay.Toe;k++)
            {
                float s=high?MeetPlan.HighJoin-PassingWay.Toe+k-1:MeetPlan.LowJoin+k;
                float z=s+1;var a=PassingAlignment.At(rail,s);var b=PassingAlignment.At(rail,z);
                float da=Mathf.Min(.074f,Mathf.Max(.0012f,MeetPlan.Offset(s))),db=Mathf.Min(.074f,Mathf.Max(.0012f,MeetPlan.Offset(z)));
                float wa=.089f*(1-(high?MeetPlan.HighJoin-s:s-MeetPlan.LowJoin)/PassingWay.Toe),wb=.089f*(1-(high?MeetPlan.HighJoin-z:z-MeetPlan.LowJoin)/PassingWay.Toe);
                var ma=a.Rotation*Vector3.right*wa;var mb=b.Rotation*Vector3.right*wb;
                foreach(float mid in new[]{-.797f,.797f})
                {
                    Vector3 P(TrackPose t,float x,float y)=>t.Position+t.Rotation*new Vector3(x,y,0);
                    var al=P(a,mid+.037f-da,0);var ar=P(a,mid+.037f,0);var bl=P(b,mid+.037f-db,0);var br=P(b,mid+.037f,0);
                    Quad(al,bl,br,ar,ma,mb,SceneryMesh.Paint(0xC0C6C9,TrackFinish71.Crown));
                    Quad(ar,br,br-Vector3.up*.067f,ar-Vector3.up*.067f,ma,mb,SceneryMesh.Paint(0x6F6B65,TrackFinish71.Upright));
                }
            }
            shut=v.ToArray();shift=move.ToArray();scratch=new Vector3[shut.Length];
            mesh=new Mesh{name=high?"East movable tongues":"West movable tongues"};mesh.MarkDynamic();mesh.vertices=shut;mesh.colors32=colors.ToArray();mesh.triangles=ix.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
            var go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            Set(high?0:1);
        }
        internal void Set(float open)
        {
            if(open==last)return;last=open;for(int i=0;i<scratch.Length;i++)scratch[i]=shut[i]+shift[i]*open;
            mesh.vertices=scratch;mesh.RecalculateBounds();
        }
    }
}
