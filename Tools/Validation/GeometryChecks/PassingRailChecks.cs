using System;using System.Linq;using System.Collections.Generic;using UnityEngine;
namespace RailSim
{
    internal static class PassingRailChecks
    {
        static void Q(bool good,string why){if(!good)throw new InvalidOperationException("Passing rail: "+why);}
        static Mesh Build(Action<SceneryMesh> action)
        {var keep=new List<Mesh>();var m=new SceneryMesh(keep);action(m);m.Flush(new Transform(),"passing QA",new Material());return keep[0];}
        static int[] Tops(Mesh m)
        {
            var a=new List<int>();for(int i=0;i<m.triangles.Length;i+=3){int k=m.triangles[i];var c=m.colors[k];if(c.r==0xB8 && c.g==0xB8 && c.b==0xB4 && m.normals[k].y>.85f)a.Add(i);}return a.ToArray();
        }
        static bool Hit(Mesh m,int[] candidates,TrackPose f,float x)
        {
            var up=f.Rotation*Vector3.up;var o=f.Position+f.Rotation*new Vector3(x,.07f,0);var v=m.positions;var t=m.triangles;
            foreach(int i in candidates)if(HaltChecks.Ray(o,-up,v[t[i]],v[t[i+1]],v[t[i+2]],out float d)&&Math.Abs(d-.07f)<.005f)return true;
            return false;
        }
        static bool Expected(float x,float s,out bool boundary)
        {
            float main=.797f,branch=PassingAlignment.LeftRailX(s);float[] es={main-.084f,main-.037f,main+.037f,branch-.037f,branch+.037f,branch+.084f};
            boundary=es.Any(n=>Math.Abs(x-n)<.003f);
            return (Math.Abs(x-main)<=.037f||Math.Abs(x-branch)<=.037f)&&!(x>main-.084f&&x<main-.037f)&&!(x>branch+.037f&&x<branch+.084f);
        }
        static void Finite(Mesh m)
        {
            var ix=m.triangles;var p=m.positions;
            for(int i=0;i<ix.Length;i+=3)
            {var a=p[ix[i]];var b=p[ix[i+1]];var c=p[ix[i+2]];Q(!float.IsNaN(a.x+a.y+a.z+b.x+b.y+b.z+c.x+c.y+c.z),"NaN");Q(Vector3.Cross(b-a,c-a).sqrMagnitude>1e-14f,"degenerate mesh");}
        }
        static void Vegetation(RailRoute main)
        {
            int original=0,reserve=0,swept=0;float minimum=999;
            for(int d=3250;d<=4450;d+=100)foreach(bool grass in new[]{false,true})
            {
                var old=new List<Mesh>();var split=new List<Mesh>();var a=new SceneryMesh(old);var b=new SceneryMesh(split);var r=new SceneryMesh(split,1400);var parent=new Transform();
                if(grass){Countryside.Verge(a,main,d);Countryside.Verge(b,main,d,null,r);}
                else{Countryside.Section(a,main,d);Countryside.Section(b,main,d,null,null,r);}
                a.Flush(parent,"Original",new Material());b.Flush(parent,"Active vegetation",new Material());if(r.HasGeometry)r.Flush(parent,"Reserve",new Material());
                var all=WorldVariantChecks.Sum(old);Q(all.SequenceEqual(WorldVariantChecks.Sum(split)),"pre-existing scenery geometry changed at "+d);original+=all.Count;
                if(split.Count>1)reserve+=split[1].triangles.Length/3;
                if(grass)continue;var m=split[0];var frame=main.At(d+50);
                for(int j=0;j<m.triangles.Length;j+=3)
                {
                    // Tree palette only; ignore the graded surface and the small building.
                    int k=m.triangles[j];var c=m.colors[k];int rgb=(c.r<<16)|(c.g<<8)|c.b;
                    if(rgb!=0x254839&&rgb!=0x34523A&&rgb!=0x45613E&&rgb!=0x315042&&rgb!=0x3D5C49&&rgb!=0x6C8339&&rgb!=0x91A44A&&rgb!=0x829944&&rgb!=0x6E913B&&rgb!=0xB1AA42&&rgb!=0xCECBB3&&rgb!=0x514638)continue;
                    float lo=999,hi=-999,yl=999,yh=-999,sl=99999,sh=-99999;
                    for(int f=0;f<3;f++){var v=m.positions[m.triangles[j+f]];float s=d+50+Vector3.Dot(v-frame.Position,frame.Rotation*Vector3.forward);
                        for(int it=0;it<2;it++){var st=PassingAlignment.At(main,s);s+=Vector3.Dot(v-st.Position,st.Rotation*Vector3.forward);}
                        var h=PassingAlignment.At(main,s);var dv=v-h.Position;float x=Vector3.Dot(dv,h.Rotation*Vector3.right),y=Vector3.Dot(dv,h.Rotation*Vector3.up);
                        lo=Math.Min(lo,x);hi=Math.Max(hi,x);yl=Math.Min(yl,y);yh=Math.Max(yh,y);sl=Math.Min(sl,s);sh=Math.Max(sh,s);}
                    if(sh<MeetPlan.LowJoin||sl>MeetPlan.HighJoin||yh<.25f||yl>6.36f)continue;
                    float gap=lo>=0?lo:hi<=0?-hi:0;minimum=Math.Min(minimum,gap);swept++;
                }
            }
            Q(reserve>0&&swept>1200&&minimum>2.25f,"active tree fouls track "+minimum);
            Console.WriteLine($"PASS: {original} original terrain/vegetation triangles identical after conditional partition; {reserve} masked only for №707. {swept} tree triangles at stock height checked, minimum {minimum:F2} m from passing-track centre.");
        }
        internal static void Run(RailRoute main)
        {
            Vegetation(main);float worstGauge=0,maxStepErr=0;double length=0;int samples=0,path=0,cast=0,grooves=0;float maxCurve=0;
            var previous=PassingAlignment.Centre(main,MeetPlan.LowJoin);var lastDir=PassingAlignment.At(main,MeetPlan.LowJoin).Rotation*Vector3.forward;
            for(float s=MeetPlan.LowJoin+.5f;s<MeetPlan.HighJoin+.1f;s+=.5f)
            {
                var a=PassingAlignment.At(main,s);var d=a.Position-previous;float u=d.magnitude;length+=u;float planned=MeetPlan.Arc(s)-MeetPlan.Arc(s-.5f);maxStepErr=Math.Max(maxStepErr,Math.Abs(u-planned));
                var dir=a.Rotation*Vector3.forward;maxCurve=Math.Max(maxCurve,(dir-lastDir).magnitude/u);previous=a.Position;lastDir=dir;path++;
            }
            double arc=MeetPlan.Arc(MeetPlan.HighJoin)-MeetPlan.Arc(MeetPlan.LowJoin);
            Q(Math.Abs(length-arc)<.09 && maxStepErr<.002f && maxCurve<.0044f,"arc mismatch "+length+"/"+arc+" curvature "+maxCurve+" step "+maxStepErr);
            foreach(float j in new[]{(float)MeetPlan.LowJoin,MeetPlan.HighJoin})
            {
                var a=PassingAlignment.At(main,j);var b=main.At(j);Q((a.Position-b.Position).magnitude<.0001f,"bad tie-in");
                int m=(int)Math.Floor(j/50)*50;float x=m%100==0?.21f:-.21f;
                var st=main.At(m);var en=main.At(m+50);var wire=Vector3.Lerp(st.Position+st.Rotation*new Vector3(x,6.1f,0),en.Position+en.Rotation*new Vector3(-x,6.1f,0),(j-m)/50f);
                Q((PassingWay.Contact(main,j)-wire).magnitude<.0002,"wire discontinuity");
            }
            for(int d=MeetPlan.LowJoin;d<MeetPlan.HighJoin;d+=100)
            {
                int end=Math.Min(d+100,MeetPlan.HighJoin);var m=Build(b=>PassingWay.Section(b,main,d,end));Finite(m);var ix=Tops(m);
                for(float s=d+.73f;s<end;s+=1.75f)
                {
                    if(s<MeetPlan.LowJoin+PassingWay.Toe || s>MeetPlan.HighJoin-PassingWay.Toe || PassingAlignment.FrogCell(s))continue;
                    var pose=PassingAlignment.At(main,s);
                    foreach(float mid in new[]{-.797f,.797f})
                    {Q(Hit(m,ix,pose,mid), "missing rail head "+s);Q(!Hit(m,ix,pose,mid+.045f),"rail wider than 74 mm "+s);samples++;}
                    // Fit both running faces to the top triangles by bisection.
                    float LeftEdge(float lo,float hi,bool left){for(int i=0;i<9;i++){float k=(lo+hi)*.5f;if(Hit(m,ix,pose,k)==left)lo=k;else hi=k;}return(lo+hi)*.5f;}
                    float ll=LeftEdge(-.797f,-.730f,true),rr=LeftEdge(.730f,.797f,false);
                    worstGauge=Math.Max(worstGauge,Math.Abs((rr-ll)-1.520f));
                }
            }
            Q(worstGauge<.004f&&samples>900,"gauge outside limit "+worstGauge);
            foreach(float f in new[]{PassingAlignment.LowFrog,PassingAlignment.HighFrog})
            {
                var m=Build(b=>PassingWay.Crossing(b,main,f));Finite(m);var ix=Tops(m);
                for(float s=PassingAlignment.FrogStart(f)+.043f;s<PassingAlignment.FrogEnd(f);s+=.17f)
                for(float x=.42f;x<1.17f;x+=.014f)
                {
                    bool want=Expected(x,s,out bool edge);if(edge)continue;bool have=Hit(m,ix,main.At(s),x);
                    Q(have==want,"blocked flange or missing steel "+s+" "+x);cast++;if(!want)grooves++;
                }
            }
            Console.WriteLine($"PASS: true procedural passing alignment {length:F3} m on 1140 m chain, {path} arc samples (worst step {maxStepErr*1000:F3} mm). {samples} rail-head samples; max fitted 1520 mm gauge error {worstGauge*1000:F3} mm. Two electrical joins, {cast} cast-frog steel/gap probes ({grooves} clear), no degenerate siding triangles.");
        }
    }
}
