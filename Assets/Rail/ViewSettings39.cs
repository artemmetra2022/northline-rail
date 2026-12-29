using UnityEngine;
namespace RailSim{
    internal static class ViewSettings39 {
        internal const string InvertKey="Northline.Camera.InvertX.039", RangeKey="Northline.Video.Range.039";
        const string InvertYKey="Northline.Camera.InvertY.039";
        internal static bool InvertY {get; private set;}
        internal static float Y(float delta)=>InvertY?-delta:delta;
        internal static Vector2 Axes(Vector2 input)=>new Vector2(X(input.x),Y(input.y));
        internal static void ToggleY()
        {
            InvertY=!InvertY;
            PlayerPrefs.SetInt(InvertYKey,InvertY?1:0);
            PlayerPrefs.Save();
        }
        internal static bool Invert{get;private set;}
        internal static int Range{get;private set;}=1;
        internal static int Revision{get;private set;}
        // Preserve existing PlayerPrefs indices, including the default (1).
        static readonly float[] scales = { .62f, 1f, 1.38f, 2f, 5000f / 1430f };
        internal static int RangeCount => scales.Length;
        internal static float Scale => scales[Range];
        internal static string RangeLabel(bool ultra)=>Mathf.RoundToInt((ultra?1430:810)*Scale)+" м";
        internal static float X(float delta)=>Invert?-delta:delta;
        internal static int Vegetation(int metres)=>Mathf.Max(200,100*Mathf.RoundToInt(metres*Scale/100f));
        internal static void Load(){InvertY=PlayerPrefs.GetInt(InvertYKey,0)!=0;Invert=PlayerPrefs.GetInt(InvertKey,0)!=0;Range=Mathf.Clamp(PlayerPrefs.GetInt(RangeKey,1),0,RangeCount-1);Revision++;}
        internal static void ToggleX(){Invert=!Invert;PlayerPrefs.SetInt(InvertKey,Invert?1:0);PlayerPrefs.Save();}
        internal static void CycleRange(){Range=(Range+1)%RangeCount;Revision++;PlayerPrefs.SetInt(RangeKey,Range);PlayerPrefs.Save();}
    }
}
