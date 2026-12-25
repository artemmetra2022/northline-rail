using UnityEngine;
namespace RailSim
{
    // Private scan maps: optional, separate from the game code and geometry.
    // These tags change only the surface response; the surveyed rail alignment,
    // sleeper dimensions, point blades, overhead wire and physics remain original.
    internal static class TrackScan35
    {
        internal const byte Bed=101,Upright=1,ClipRust=2,Tie=51,Clip=151;
        internal const int AtlasSize=1024;
        internal static Color32 Finish(Color32 c,byte tag)=>new Color32(c.r,c.g,c.b,tag);
        internal static bool Bind(Material corridor)
        {
            const string optional="TrackScan35/";
            var colour=Resources.Load<Texture2D>(optional+"TrackScanColour");
            var relief=Resources.Load<Texture2D>(optional+"TrackScanRelief");
            bool ready=colour&&relief&&colour.width==AtlasSize&&colour.height==AtlasSize&&relief.width==AtlasSize&&relief.height==AtlasSize;
            // Do not partially activate the atlas. Missing/private-disabled assets retain
            // the original Corridor response, including original grayscale relief and fog.
            if(ready){corridor.SetTexture("_TrackScanColour35",colour);corridor.SetTexture("_TrackScanRelief35",relief);}
            corridor.SetVector("_TrackScan35",new Vector4(ready?1f:0f,.88f,1f,0f));
            return ready;
        }
    }
}
