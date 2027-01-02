using System;
using UnityEngine;
using static RailSim.SceneryMesh;
namespace RailSim
{
    // Installation hardware, not part of the authored Blender signal. Preserve the rail-frame signal transform and optical alignment.
    // The donor has four bearing surfaces at different levels. A pad below the mast alone leaves the cabinet and two ladder feet floating.
    internal static class SignalFoundation37
    {
        internal const string Name="Монтажное основание светофора";
        static readonly Color32 Top=Paint(0x9B9A91,Stone),Side=Paint(0x777A75,Stone);
        // Locate the exact submitted terrain triangles directly below a world-space point, including curved/graded alignments and reversed faces.
        internal static float GroundY(RailRoute main,float hint,Vector3 point){
            float s=hint;var f=main.At(s);float x=Vector3.Dot(point-f.Position,f.Rotation*Vector3.right);
            for(int i=0;i<5;i++){
                var a=Countryside.Surface(main,x,s);float ex=point.x-a.x,ez=point.z-a.z;
                if(ex*ex+ez*ez<.00000010f)return a.y;
                var u=(Countryside.Surface(main,x+.16f,s)-a)/.16f;var v=(Countryside.Surface(main,x,s+.16f)-a)/.16f;
                float det=u.x*v.z-u.z*v.x;if(Mathf.Abs(det)<.01f)break;
                x+=(ex*v.z-ez*v.x)/det;s+=(u.x*ez-u.z*ex)/det;
            }
            return Countryside.Surface(main,x,s).y;
        }
        internal static void Install(System.Collections.Generic.List<Mesh> owned,Transform parent,Material finish,RailRoute route,float hint,TrackPose face,bool stationPlatform,bool studio=false){
            if(route==null)throw new ArgumentNullException(nameof(route));
            if(stationPlatform)return; // M2: original bearing faces are already seated 0..90 mm into the 1.066 m solid walkable platform.
            var m=new SceneryMesh(owned,96);var pose=new TrackPose(face.Position+face.Rotation*Vector3.right*SignalOptics34.X,face.Rotation);
            Pad(m,pose,route,hint,studio,0,0,.79f,.79f,-.090f);
            Pad(m,pose,route,hint,studio,1.15f,.20f,.88f,.61f,-.020f);
            Pad(m,pose,route,hint,studio,-.22f,.46f,.185f,.185f,0f);
            Pad(m,pose,route,hint,studio, .22f,.46f,.185f,.185f,0f);
            if(m.HasGeometry)m.Flush(parent,Name,finish);
        }
        static void Pad(SceneryMesh m,TrackPose source,RailRoute route,float hint,bool studio,float cx,float cz,float w,float l,float bottomOfOriginal){
            // Bearing plane wraps 4 mm into the original footprint (no visible seam or z-fighting). Bottom is embedded by 12 cm.
            float h=bottomOfOriginal+.004f;var top=new Vector3[4];var bottom=new Vector3[4];
            for(int i=0;i<4;i++){float x=cx+((i==0||i==1)?-w:w)*.5f,z=cz+((i==0||i==3)?-l:l)*.5f;
                top[i]=source.Position+source.Rotation*new Vector3(x,h,z);}
            bool exposed=false;for(int i=0;i<4;i++){
                var a=top[i];float land=studio?route.At(hint).Position.y-.80f:GroundY(route,hint,a);if(a.y>land+.001f)exposed=true;
                bottom[i]=new Vector3(a.x,Math.Min(land-.12f,a.y-.12f),a.z);}
            if(!exposed)return;
            m.Face(top[0],top[1],top[2],top[3],Top);
            for(int i=0;i<4;i++){int j=(i+1)%4;m.Face(top[j],top[i],bottom[i],bottom[j],Side);}
            m.Face(bottom[3],bottom[2],bottom[1],bottom[0],Side);
        }
    }
}
