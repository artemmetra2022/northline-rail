using System;
using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;
namespace UnityEngine
{
    internal static class Time{public static float unscaledTime;public static double realtimeSinceStartupAsDouble;}
    public enum LightType{Directional,Point}public enum LightShadows{None,Soft,Hard}
    public class Light:Component{public LightType type;public Color color;public bool enabled;public float range,intensity,shadowStrength,shadowBias,shadowNormalBias;public LightShadows shadows;}
    public class Camera:Component{public float nearClipPlane=.035f,fieldOfView=60;public int pixelHeight=720;
        public Vector3 WorldToScreenPoint(Vector3 world){var v=transform.InverseTransformPoint(world);float a=pixelHeight*.5f/(float)Math.Tan(fieldOfView*Math.PI/360f);return new Vector3(Screen.width*.5f+v.x*a/v.z,Screen.height*.5f+v.y*a/v.z,v.z);}
        public float farClipPlane;public bool allowHDR,allowMSAA;internal UniversalAdditionalCameraData data=new UniversalAdditionalCameraData();}
    public enum FogMode{Linear}public enum AnisotropicFiltering{ForceEnable}
    public static class QualitySettings{public static RenderPipelineAsset renderPipeline;public static int vSyncCount;public static AnisotropicFiltering anisotropicFiltering;public static float lodBias;public static bool realtimeReflectionProbes;}
    public static class RenderSettings{public static bool fog;public static FogMode fogMode;public static AmbientMode ambientMode;public static Color fogColor,ambientSkyColor,ambientEquatorColor,ambientGroundColor;
        public static float fogStartDistance,fogEndDistance;public static Light sun;public static Material skybox;}
    public class ReflectionProbe:Component{public static int Calls;public ReflectionProbeMode mode;public ReflectionProbeRefreshMode refreshMode;public ReflectionProbeTimeSlicingMode timeSlicingMode;
        public Vector3 size;public float blendDistance,farClipPlane;public bool hdr,enabled;public int resolution;public int RenderProbe(){return ++Calls;}}
}
namespace UnityEngine.Rendering
{
    public enum AmbientMode{Trilight} public enum ReflectionProbeMode{Realtime}public enum ReflectionProbeRefreshMode{ViaScripting}public enum ReflectionProbeTimeSlicingMode{IndividualFaces}
    public class RenderPipelineAsset:UnityEngine.Object{}
    public static class GraphicsSettings{public static RenderPipelineAsset currentRenderPipeline=new UniversalRenderPipelineAsset();}
    public class Volume:UnityEngine.Component{public bool isGlobal;public VolumeProfile profile=new VolumeProfile();}
    public class VolumeProfile:UnityEngine.Object{public T Add<T>()where T:new()=>new T();}
}
namespace UnityEngine.Rendering.Universal
{
    public class UniversalRenderPipelineAsset:RenderPipelineAsset{public float renderScale,shadowDistance;public int msaaSampleCount,mainLightShadowmapResolution,shadowCascadeCount;}
    public class UniversalAdditionalCameraData{public bool renderShadows,renderPostProcessing;}
    public static class Extensions{public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this UnityEngine.Camera c)=>c.data;}
    public class Param<T>{public T value;public void Override(T t){value=t;}}
    public enum TonemappingMode{Neutral}
    public class Tonemapping{public Param<TonemappingMode> mode=new Param<TonemappingMode>();}
    public class Bloom{public Param<float> threshold=new Param<float>(),intensity=new Param<float>(),scatter=new Param<float>();public Param<bool> highQualityFiltering=new Param<bool>();}
    public class ColorAdjustments{public Param<float> saturation=new Param<float>(),contrast=new Param<float>();}
}

namespace UnityEngine
{
 
 public enum TouchPhase{Began,Stationary,Moved,Ended,Canceled}public static class Screen{public static int width=1280,height=720;public static Rect safeArea=new Rect(0,0,1280,720);}
 public enum RenderMode{WorldSpace,ScreenSpaceOverlay}public class Canvas:Component{public RenderMode renderMode;public float scaleFactor=1;public int sortingOrder;}public class CanvasRenderer:Component{}
 public enum HorizontalWrapMode{Overflow}public enum VerticalWrapMode{Overflow}
}
namespace UnityEngine.UI{public class Text:UnityEngine.Component{public UnityEngine.RectTransform rectTransform=>(UnityEngine.RectTransform)transform;public bool raycastTarget;public UnityEngine.Font font;public int fontSize;public UnityEngine.Color color;public UnityEngine.TextAnchor alignment;public UnityEngine.HorizontalWrapMode horizontalOverflow;public UnityEngine.VerticalWrapMode verticalOverflow;public string text;}}
