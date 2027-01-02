using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    // One dynamic canvas mesh for the whole plan. The exact RailRoute sampled
    // here (including vertical alignment) is also passed to the stock and track.
    internal sealed class StudioPlot : MaskableGraphic
    {
        internal sealed class Lens
        {
            internal float Zoom=1;
            internal Vector2 Shift;
            internal void Reset(){Zoom=1; Shift=Vector2.zero;}
        }
        static readonly Color32 Grid=new Color32(38,68,80,255), Rail=new Color32(173,203,209,255),
            Active=new Color32(255,190,64,255), Dark=new Color32(11,30,40,255), Mint=new Color32(95,235,206,255),
            Red=new Color32(255,109,91,255), Blue=new Color32(113,181,255,255);
        static readonly Color32[] Terrain={
            new Color32(27,73,60,255), new Color32(67,89,59,255),
            new Color32(76,84,55,255), new Color32(32,72,101,255)
        };
        RectTransform[] signs;
        Rect[] placed;
        StudioLine line;
        RailRoute rail;
        Lens lens;
        int selected;
        Vector2 centre, size;
        float scale;
        internal void Bind(StudioBook book,RailRoute route,Lens view)
        {
            raycastTarget=false;
            line=book.Line; selected=book.Index; rail=route; lens=view;
            size=rectTransform.sizeDelta;
            var lo=Vector2.zero; var hi=Vector2.zero;
            for (int i=0;i<=line.Length;i+=10)
            {
                var point=Flat(i);
                lo=Vector2.Min(lo,point); hi=Vector2.Max(hi,point);
            }
            centre=(hi+lo)*.5f;
            scale=Mathf.Min((size.x-88)/Mathf.Max(1,hi.x-lo.x),(size.y-94)/Mathf.Max(1,hi.y-lo.y));
            Pan(Vector2.zero);
        }
        internal void Labels(RectTransform[] labels)
        {
            signs=labels;
            placed=new Rect[labels.Length];
            Arrange();
        }
        void Arrange()
        {
            if (signs==null) return;
            int count=0;
            for (int i=0;i<signs.Length;i++)
            {
                var sign=signs[i];
                if (!sign) continue;
                var pin=Point(line.Start(i));
                bool show=false;
                if (pin.x>=0 && pin.x<=size.x && pin.y>=0 && pin.y<=size.y)
                {
                    float w=sign.sizeDelta.x, h=sign.sizeDelta.y;
                    for (int k=0;k<4;k++)
                    {
                        float x=Mathf.Clamp(pin.x-w*.5f,4,size.x-w-4);
                        float y=pin.y+(k%2==0?-h-44:44)+(k>=2?(k==2?-h-5:h+5):0);
                        if (y<2 || y+h>size.y-2) continue;
                        var area=new Rect(x-3,y-2,w+6,h+4);
                        bool free=true;
                        for (int n=0;n<count;n++) if (placed[n].Overlaps(area)) {free=false; break;}
                        if (!free) continue;
                        sign.anchoredPosition=new Vector2(x,-y);
                        placed[count++]=area; show=true; break;
                    }
                }
                sign.gameObject.SetActive(show);
            }
        }
        Vector2 Flat(float chain)
        {
            var p=rail.At(chain).Position;
            return new Vector2(p.z,p.x);
        }
        Vector2 Point(float chain)=>size*.5f+(Flat(chain)-centre)*(scale*lens.Zoom)+lens.Shift;
        internal void CentreSelection()
        {
            lens.Shift=(centre-Flat(line.Start(selected)+line.Sections[selected].Metres*.5f))*(scale*lens.Zoom);
            Pan(Vector2.zero);
        }
        internal void Pan(Vector2 delta)
        {
            Vector2 bound=size*(lens.Zoom*.5f);
            lens.Shift=Vector2.Min(bound,Vector2.Max(-bound,lens.Shift+delta));
            Arrange();
            SetVerticesDirty();
        }
        internal void Zoom(float multiple,Vector2 anchor)
        {
            float old=lens.Zoom;
            lens.Zoom=Mathf.Clamp(old*multiple,1,16);
            Pan((anchor-size*.5f-lens.Shift)*(1-lens.Zoom/old));
            if (lens.Zoom==1) { lens.Reset(); Arrange(); }
        }
        internal int Pick(Vector2 tap)
        {
            float best=44*44;
            int index=-1;
            var a=Point(0);
            for (int s=10;s<=line.Length;s+=10)
            {
                var b=Point(s); var d=b-a;
                float t=Mathf.Clamp01(Vector2.Dot(tap-a,d)/Mathf.Max(.0001f,d.sqrMagnitude));
                float error=(tap-(a+t*d)).sqrMagnitude;
                if (error<best) { best=error; index=line.SectionAt(s-1); }
                a=b;
            }
            return index;
        }

        static int Vertex(VertexHelper mesh,Vector2 point,Color32 ink)
        {
            int id=mesh.currentVertCount;
            mesh.AddVert(new Vector3(point.x,-point.y,0),ink,Vector2.zero);
            return id;
        }
        static void Line(VertexHelper mesh,Vector2 a,Vector2 b,float thickness,Color32 ink)
        {
            var n=new Vector2(b.y-a.y,a.x-b.x).normalized*(thickness*.5f);
            int i=Vertex(mesh,a-n,ink);
            Vertex(mesh,a+n,ink); Vertex(mesh,b+n,ink); Vertex(mesh,b-n,ink);
            mesh.AddTriangle(i,i+1,i+2); mesh.AddTriangle(i,i+2,i+3);
        }
        static void Disc(VertexHelper mesh,Vector2 p,float radius,Color32 ink)
        {
            int c=Vertex(mesh,p,ink);
            for (int k=0;k<=20;k++)
            {
                float t=Mathf.PI*k/10;
                int v=Vertex(mesh,p+new Vector2(Mathf.Sin(t),Mathf.Cos(t))*radius,ink);
                if (k>0) mesh.AddTriangle(c,v-1,v);
            }
        }
        static void Station(VertexHelper mesh,Vector2 p)
        {
            Disc(mesh,p,13,Dark); Disc(mesh,p,10,Mint); Disc(mesh,p,5,Dark);
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (line==null) return;
            Vector2 origin=Point(0);
            float step=100*scale*lens.Zoom;
            while (step<28) step*=2;
            for(float x=Mathf.Repeat(origin.x,step);x<size.x;x+=step)
                Line(mesh,new Vector2(x,0),new Vector2(x,size.y),1,Grid);
            for(float y=Mathf.Repeat(origin.y,step);y<size.y;y+=step)
                Line(mesh,new Vector2(0,y),new Vector2(size.x,y),1,Grid);
            int start=0;
            for (int i=0;i<line.Count;i++)
            {
                var section=line.Sections[i];
                var a=Point(start);
                for (int j=10;j<=section.Metres;j+=10)
                {
                    var b=Point(start+j);
                    Line(mesh,a,b,24,Terrain[(int)section.Land]);
                    if (j%100==0 && step>37)
                    {
                        var tick=new Vector2(b.y-a.y,a.x-b.x).normalized*8;
                        Line(mesh,b-tick,b+tick,2,Rail);
                    }
                    a=b;
                }
                start+=section.Metres;
            }
            start=0;
            for (int i=0;i<line.Count;i++)
            {
                var s=line.Sections[i];
                var a=Point(start);
                for (int j=10;j<=s.Metres;j+=10)
                {
                    var b=Point(start+j);
                    Line(mesh,a,b,i==selected?9:5,i==selected?Active:Rail);
                    a=b;
                }
                if(s.Passing){
                    var last=Point(start+310);
                    for(int metre=0;metre<=1140;metre+=10){
                        var next=Point(start+310+metre)+new Vector2(0,-MeetPlan.Offset(MeetPlan.LowJoin+metre)*3);
                        Line(mesh,last,next,4,Mint);last=next;
                    }
                }
                if (s.Signal!=StudioSignal.None)for(int facing=-1;facing<=1;facing+=2)
                {
                    if(s.Facing!=0&&s.Facing!=facing)continue;
                    var b=Point(start+s.Post); var tip=b+new Vector2(0,27*facing);
                    Line(mesh,b,tip,2,Rail);
                    Disc(mesh,tip,10,Dark);
                    Disc(mesh,tip,7,s.Signal==StudioSignal.Hold?Red:s.Signal==StudioSignal.Yellow?Active:Mint);
                }
                if (s.Object!=StudioObject.None)
                {
                    var b=Point(start+s.Site);
                    int side=s.Object==StudioObject.Bridge?-1:s.Side;
                    var tip=b+new Vector2(0,side*(side==1 && Mathf.Abs(s.Site-s.Post)*scale*lens.Zoom<24?50:26));
                    Line(mesh,b,tip,2,Blue);
                    Line(mesh,tip-Vector2.right*6,tip+Vector2.right*6,12,Blue);
                }
                start+=s.Metres;
            }
            // Draw node rings last, above both connecting rails.
            Station(mesh,origin);
            for (int i=0;i<line.Count;i++)
            {
                var pin=Point(line.Start(i+1));
                if (line.Sections[i].Station!="") Station(mesh,pin); else Disc(mesh,pin,6,Rail);
            }
        }
    }
}
