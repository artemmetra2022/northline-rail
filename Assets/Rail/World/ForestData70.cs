using UnityEngine;

namespace RailSim
{
    // All content comes from the same player. Unity handles compression, texture
    // colour space, upload and lifetime; never instantiate a second copy of a map.
    internal static class ForestData70
    {
        internal const string Path70="Forest70/";
        const string Data="Track71/";
        static bool? available;
        internal static bool Available {
            get {
                if(!available.HasValue)
                    available=Resources.Load<Shader>(Path70+"ForestSurface") &&
                              Resources.Load<TextAsset>(Data+"Oak") &&
                              Resources.Load<TextAsset>(Data+"Fir");
                return available.Value;
            }
        }

        internal static byte[] Geometry(string name){
            var asset=Resources.Load<TextAsset>(Data+name);
            byte[] packet=asset.bytes;
            Resources.UnloadAsset(asset);
            return packet;
        }
        internal static Texture2D Texture(string name)=>Resources.Load<Texture2D>(Data+name);
    }
}
