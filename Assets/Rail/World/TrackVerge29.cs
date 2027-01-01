using System;
using UnityEngine;
using static RailSim.SceneryMesh;
namespace RailSim
{
    // Original mesh-only trackside grasses, not a row of crossed flat cards.
    // Patch centres respect the rendered ground and the two optional site masks.
    internal static class TrackVerge29
    {
        static float U(System.Random r)=>(float)r.NextDouble();
        static Color32 C(int rr,int g,int b)=>new Color32((byte)rr,(byte)g,(byte)b,Matte);
        internal static void Shoulder(SceneryMesh m,RailRoute route,int start)
        {
            // The scan supplies the bulk of the stone field. Only a few broken
            // chips rise above its silhouette at the close shoulder; they never
            // intersect the rail, moving points, sleeper ends or station deck.
            var rng=new System.Random(unchecked(19551+start*37));
            for(int j=0;j<20;j++)
            {
                float s=start+1.4f+97.2f*U(rng),side=U(rng)<.5f?-1:1;
                float centre=1.61f+.70f*U(rng);
                if(side>0 && s>=MeetPlan.LowJoin-22 && s<=MeetPlan.HighJoin+22)continue;
                int chips=2+rng.Next(3);for(int k=0;k<chips;k++)
                {
                    float d=s+(U(rng)-.5f)*1.1f,ax=centre+(U(rng)-.5f)*.19f;
                    if(side>0 && (d>=-188&&d<=20||d>=ServicePlan.DeckStart-2&&d<=ServicePlan.DeckEnd+2||d>=2812&&d<=3021||d>=CapeTerminal.Start-2&&d<=CapeTerminal.End+2) && ax>2.05f)continue;
                    float x=side*ax;float y=-.24f-Mathf.Clamp01((ax-1.62f)/1.03f)*.55f;
                    var f=route.At(d);var p=f.Position+f.Rotation*new Vector3(x,y-.009f,0);float w=.021f+.044f*U(rng),h=.015f+.032f*U(rng);
                    var t=f.Rotation*new Vector3(1,-(ax>1.62f?side*.534f:0),0);
                    var z=f.Rotation*Vector3.forward;var up=f.Rotation*Vector3.up;
                    var a=p-t*w*.84f-z*w*.58f;var b=p-t*w*.58f+z*w*.87f;
                    var c=p+t*w*.70f+z*w*.62f;var e=p+t*w*.92f-z*w*.48f;
                    var aa=a+up*h*.50f+t*w*.12f;var bb=b+up*h*.73f+t*w*.13f;
                    var cc=c+up*h-t*w*.18f;var ee=e+up*h*.59f-t*w*.10f;
                    int n=rng.Next(43);bool warm=U(rng)<.28f;
                    var col=warm?C(91+n,79+n,70+n):C(76+n,76+n,75+n);
                    m.Face(aa,bb,cc,ee,col);m.Face(a,b,bb,aa,col);m.Face(b,c,cc,bb,col);
                    m.Face(c,e,ee,cc,col);m.Face(e,a,aa,ee,col);
                }
            }
        }
        internal static void Section(SceneryMesh m,RailRoute route,int start,SceneryMesh local,SceneryMesh passing,bool branch=false)
        {
            var rng=new System.Random(unchecked(31457+start*71+(branch?1237:0)));
            for(int i=0;i<(start< -350?820:130);i++)
            {
                float s=start+U(rng)*100,side=U(rng)>.5f?1:-1;
                if(s< -350 && (s<FleetDrive35.ShedCentre+82 || (s>Tunnel49.DepotIn-9 && s<Tunnel49.DepotOut+9)))continue;
                float x=side*(2.92f+(start< -350?10f:5.23f)*U(rng));
                if(SortPlan78.Reserve(s,x))continue;
                if(start< -350&&s< -572&&x< -7.86f)continue;
                float patch=Mathf.PerlinNoise(815+s*.060f,38+x*.115f);
                if(Mathf.Abs(s-Crossing38.Site)<5.4f)continue;
                if(s>=Junction45.Toe)x=(branch?1:-1)*VegPlan.East(s)+x/Mathf.Cos(Junction45.Heading(s));
                if(s>=Junction45.Toe-5&&!VegPlan.OpenGround(s,x,.3f))continue;
                if(U(rng)>(.23f+.92f*patch))continue;
                if(side>0 && ((s>=-230&&s<145)||(s>=2760&&s<3145)||(s>=5205&&s<5455)))continue;
                var mesh=local!=null&&ServicePlan.SiteStrip(s,x)?local:passing!=null&&MeetPlan.Site(s,x)?passing:m;
                var root=Countryside.Surface(route,x,s)-Vector3.up*.016f;
                bool dry=Mathf.Abs(x)<4.0f||U(rng)<.17f;float baseAngle=U(rng)*6.283185f;
                int blades=3+rng.Next(4);float cluster=(.68f+.61f*U(rng))*(dry?.81f:1);
                for(int k=0;k<blades;k++)
                {
                    float a=baseAngle+6.283185f*(k+U(rng)*.52f)/blades;
                    var tilt=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var cross=new Vector3(-tilt.z,0,tilt.x);
                    float h=cluster*(.14f+U(rng)*.26f),w=(.006f+.008f*U(rng))*cluster;
                    var stem=root+tilt*(.012f+.056f*U(rng));
                    float lean=(.15f+.38f*U(rng))*h;
                    var mid=stem+Vector3.up*(h*.62f)+tilt*lean*.29f;
                    var tip=stem+Vector3.up*h+tilt*lean+cross*(.016f*(U(rng)-.5f));
                    Vector3 l0=stem-cross*w,r0=stem+cross*w,l1=mid-cross*(w*.61f),r1=mid+cross*(w*.61f);
                    int n=rng.Next(18);
                    var foot=dry?C(91+n,89+n,54+n/2):C(51+n,70+n,38+n/2);
                    var face=dry?C(142+n,134+n,87+n):C(94+n,117+n,63+n);
                    var light=dry?C(171+n,159+n,113+n):C(129+n,143+n,82+n);
                    mesh.FacePaint(l0,l1,r1,r0,foot,face,face,foot);
                    mesh.TrianglePaint(l1,tip,r1,face,light,face);
                    mesh.FacePaint(r0,r1,l1,l0,foot,face,face,foot);
                    mesh.TrianglePaint(r1,tip,l1,face,light,face);
                }
            }
        }
    }
}
