// COMPILE-ONLY EXTERNAL-PACKAGE ADAPTER: NOT UNITY IMPLEMENTATION; DON'T SHIP OR RUN.
// All UnityEngine APIs are real; this represents only missing Core RP/URP package declarations.
using UnityEngine;
namespace UnityEngine.Rendering
{
    public class Volume : MonoBehaviour
    {
        public bool isGlobal { get; set; }
        public VolumeProfile profile { get; set; }
    }
    public class VolumeProfile : ScriptableObject
    {
        public T Add<T>(bool overrides=false) where T:VolumeComponent => throw new System.NotSupportedException();
    }
    public abstract class VolumeComponent : ScriptableObject { }
    public abstract class VolumeParameter<T>
    {
        public void Override(T x) => throw new System.NotSupportedException();
    }
    public class FloatParameter:VolumeParameter<float> {}
    public class MinFloatParameter:FloatParameter {}
    public class ClampedFloatParameter:FloatParameter {}
    public class BoolParameter:VolumeParameter<bool> {}
}
namespace UnityEngine.Rendering.Universal
{
    public abstract class UniversalRenderPipelineAsset : RenderPipelineAsset
    {
        public float renderScale { get; set; }
        public int msaaSampleCount { get; set; }
        public int mainLightShadowmapResolution { get; set; }
        public float shadowDistance { get; set; }
        public int shadowCascadeCount { get; set; }
        public float cascade2Split { get; set; }
        public float shadowDepthBias { get; set; }
        public float shadowNormalBias { get; set; }
    }
    public class UniversalAdditionalCameraData : MonoBehaviour
    {
        public bool renderShadows { get; set; }
        public CameraOverrideOption requiresDepthOption { get; set; }
        public bool renderPostProcessing { get; set; }
    }
    public static class CameraExtensions
    {
        public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera camera) => throw new System.NotSupportedException();
    }
    public enum TonemappingMode { None, Neutral, ACES }
    public class TonemappingModeParameter:VolumeParameter<TonemappingMode> {}
    public class Tonemapping : VolumeComponent { public TonemappingModeParameter mode; }
    public class Bloom:VolumeComponent
    {
        public MinFloatParameter threshold,intensity;
        public ClampedFloatParameter scatter;
        public BoolParameter highQualityFiltering;
    }
    public class ColorAdjustments:VolumeComponent { public ClampedFloatParameter saturation,contrast; public FloatParameter postExposure; }
}

namespace UnityEngine.Rendering.Universal{
 public enum CameraOverrideOption{Off,On,UsePipelineSettings}
 public class Vignette:VolumeComponent{public ClampedFloatParameter intensity,smoothness;public BoolParameter rounded;}
}
