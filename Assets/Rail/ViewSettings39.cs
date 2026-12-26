using UnityEngine;
namespace RailSim{
    internal static class ViewSettings39 {
        internal const string InvertKey="Northline.Camera.InvertX.039", RangeKey="Northline.Video.Range.039";
        const string InvertYKey="Northline.Camera.InvertY.039";
        internal static bool InvertY {get; private set;}
        internal static float Y(float delta)=>InvertY?-delta:delta;
        internal static void ToggleY()
        {
            InvertY=!InvertY;
            PlayerPrefs.SetInt(InvertYKey,InvertY?1:0);
            PlayerPrefs.Save();
        }
        internal static bool Invert{get;private set;}
        internal static int Range{get;private set;}=1;
        internal static int Revision{get;private set;}
        internal static float Scale=>Range==0?.62f:Range==2?1.38f:1f;
        internal static string RangeLabel(bool ultra)=>Mathf.RoundToInt((ultra?1430:810)*Scale)+" м";
        internal static float X(float delta)=>Invert?-delta:delta;
        internal static int Vegetation(int metres)=>Mathf.Max(200,100*Mathf.RoundToInt(metres*Scale/100f));
        internal static void Load(){InvertY=PlayerPrefs.GetInt(InvertYKey,0)!=0;Invert=PlayerPrefs.GetInt(InvertKey,0)!=0;Range=Mathf.Clamp(PlayerPrefs.GetInt(RangeKey,1),0,2);Revision++;}
        internal static void ToggleX(){Invert=!Invert;PlayerPrefs.SetInt(InvertKey,Invert?1:0);PlayerPrefs.Save();}
        internal static void CycleRange(){Range=(Range+1)%3;Revision++;PlayerPrefs.SetInt(RangeKey,Range);PlayerPrefs.Save();}
    }
}
