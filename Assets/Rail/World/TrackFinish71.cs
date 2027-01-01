using UnityEngine;

namespace RailSim
{
    // Alpha selectors are part of the Corridor mesh protocol, not opacity.
    internal static class TrackFinish71
    {
        internal const byte Bed=101,Tie=51,Upright=1,Clip=151,ClipRust=2,Crown=152;
        internal static Color32 Finish(Color32 paint,byte layer){
            paint.a=layer;
            return paint;
        }
        // Shared end cross-section of NL-1520 in metres. Morph only the last
        // 6 m of the approach so the ballast does not end in a visible step.
        static readonly Vector2[] bed={
            new Vector2(-1.88f,-.466f),new Vector2(-1.52f,-.292f),new Vector2(-1.34f,-.277f),
            new Vector2(-.56f,-.276f),new Vector2(-.23f,-.288f),new Vector2(0,-.294f),
            new Vector2(.23f,-.288f),new Vector2(.56f,-.276f),new Vector2(1.34f,-.277f),
            new Vector2(1.52f,-.292f),new Vector2(1.88f,-.466f)
        };
        internal static float Mix(float s){
            float d=Mathf.Min(Mathf.Abs(s-Junction45.OakCentre)-Junction45.OakHalf,
                              Mathf.Abs(s-Junction45.FirCentre)-Junction45.FirHalf);
            return Mathf.Clamp01(1-d/6);
        }
        internal static void Join(SceneryMesh m,TrackPose a,TrackPose b,float wa=1,float wb=1,float level=-.24f){
            Vector3 At(TrackPose p,int i,float w){
                Vector2 q=bed[i];
                bool edge=i==0||i==bed.Length-1;
                float x=Mathf.Lerp(edge?Mathf.Sign(q.x)*2.65f:q.x*(1.62f/1.52f),q.x,w);
                float y=Mathf.Lerp(edge?-.79f:level,q.y,w);
                return p.Position+p.Rotation*new Vector3(x,y,0);
            }
            Vector3 l=At(a,0,wa),r=At(b,0,wb);
            for(int i=1;i<bed.Length;i++){
                Vector3 v=At(a,i,wa),u=At(b,i,wb);
                m.Face(l,r,u,v,SceneryMesh.Paint(0x7F7871,Bed));
                l=v;r=u;
            }
        }
        internal static void Bind(Material material){
            material.SetTexture("_Quarry71",Resources.Load<Texture2D>("Track71/Quarry"));
            material.SetTexture("_Tooling71",Resources.Load<Texture2D>("Track71/Tooling"));
        }
    }
}
