# Unity API compile-only verification (Northline)

## Result

49 production runtime C# files under Assets/Rail (excluding Editor subdirectories) compiled twice successfully with .NET SDK 8.0 (8.0.408 or 8.0.428), Roslyn C# 9, NETStandard 2.1, and actual Unity 6000.3.15f1 server playback managed DLL references:
- UNITY_ANDROID / UNITY_6000_3_OR_NEWER — exit 0, no diagnostic (the MobileDisplay Android branch compiles).
- UNITY_EDITOR / UNITY_6000_3_OR_NEWER — exit 0, no diagnostic (this is only the runtime C# conditional branch, not Editor tooling compilation).
The adapter and source-built package dependencies are described below. This is not a Unity Editor import, Android APK build, render test, device performance result, or full package compatibility guarantee.

## Exact provenance

- Unity project revision c1aa84e375f6, version 6000.3.15f1.
- Public official Linux Server playback archive: https://download.unity3d.com/download_unity/c1aa84e375f6/LinuxEditorTargetInstaller/UnitySetup-Linux-Server-Support-for-Editor-6000.3.15f1.tar.xz
- Archive size 161904592 B; SHA-256 fef5a1b59adbccdb70270fa1059c7e97dcd010e35a7b7556d80672023ebfd6cc.
- Extract only 78 DLLs from linux64_server_development_mono/Data/Managed, including CoreModule, AudioModule, AndroidJNIModule, UI modules, Physics module, etc. Do not execute them or include them in the project archive.
- UGUI 2.0.0 official source: https://github.com/Unity-Technologies/uGUI/tree/3e092c11f60dd602a7e59e2c7b5a0bc94a654c77/com.unity.ugui
- Source archive: https://codeload.github.com/Unity-Technologies/uGUI/tar.gz/3e092c11f60dd602a7e59e2c7b5a0bc94a654c77 ; SHA-256 331408d9463e758f3f78029fe4f31b60f4e585615a2994a77d97dbbf074016b9.
- Built source subset UnityEngine.UI.dll from all 88 official UGUI runtime .cs files (not TMP) with PACKAGE_PHYSICS, PACKAGE_PHYSICS2D, PACKAGE_ANIMATION. The server playback reference lacks UGUIHelpURL (compile-only local metadata attribute replacement) and UIElementsUtility.isCommandActionKeyPlatform (therefore PACKAGE_UITOOLKIT not defined). Northline does not use UGUI's Toolkit integration. UGUI source compile emitted CS9258 informational diagnostic in Slider.cs, no errors. No package DLL republished.
- URP 17.3.0 official sources in Graphics 6000.3/staging (GitHub branch commit observed 557f6ac22b948284f57ffae6a789751fd1f63620): https://github.com/Unity-Technologies/Graphics/tree/557f6ac22b948284f57ffae6a789751fd1f63620/Packages/com.unity.render-pipelines.universal
- Exact public registry .tgz URLs for URP17.3.0 and UGUI2.0.0 returned HTTP 404. Instead, a narrow compile-only declaration adapter for Core RP/URP was manually cross-checked against official package sources (the project consumes no other Core RP/URP API); the adapter does not implement/render URP. It covers Volume.profile/isGlobal, VolumeProfile.Add<T>, VolumeParameter<T>.Override, the three relevant volume overrides and fields, pipeline asset quality properties (renderScale, msaaSampleCount, mainLightShadowmapResolution, shadowDistance, shadowCascadeCount), and camera extension + renderShadows/renderPostProcessing. Names, field/property types, getters/setters, type constraint and enum values were checked. Full base-class hierarchy and behavior aren't modeled. 
- Official runtime Engine calls including Screen.currentResolution.refreshRateRatio.value and FrameTimingManager.GetLatestTimings(1, timingBuffer), CaptureFrameTimings(), IsFeatureEnabled(), as well as FrameTiming.frameStartTimestamp / cpuMainThreadFrameTime / gpuFrameTime, compile directly; no stand-in for these types exists.

## Reproduction

From a clean checkout run `bash Tools/Validation/UnityApi/run.sh /absolute/path/to/dotnet-sdk /absolute/new/work-directory`. The output directory must be outside the Unity project. The scripts fetch and hash-check the official sources, build the compile-only references, and compile the Android, Editor and Windows standalone conditional branches. No editor or player is launched. The downloaded archives, official binaries and locally built DLLs are not part of this source distribution.

## 0.3.1: independent Editor API pass (no native Editor)

The original 49-script count above is historical (0.2.7). As of 0.3.1 there are 68 runtime scripts and two editor scripts. To validate the latter obtain the official free Linux Editor archive for revision c1aa84e375f6, do not launch or bundle it:
https://download.unity3d.com/download_unity/c1aa84e375f6/LinuxEditorInstaller/Unity-6000.3.15f1.tar.xz .
The archived byte length is 4,480,426,000; published ETag/observed full archive MD5 a55330e80b8053e4b0a0cbe1368fa82a. Extract only Editor/Data/Managed/*UnityEditor*.dll and com.unity.render-pipelines.universal/Runtime/Data/UniversalRenderPipelineAsset.cs + Runtime/UniversalRendererData.cs from Editor/Data/Resources/PackageManager/BuiltInPackages. They are intentionally NOT redistributed.
```sh
python Tools/Validation/UnityApi/compile-editor31.py --project . --sdk /abs/dotnet-sdk --kit /abs/prepared-unity-refs --editor-root /abs/Editor/Data/Managed --urp /abs/Editor/Data/Resources/PackageManager/BuiltInPackages/com.unity.render-pipelines.universal
```
The two assembly split models the real editor/runtime build boundary. All UnityEditor APIs use the genuine managed assemblies (56 including the type forwarder); UnityEngine uses 78 genuine server playback DLLs. UGUI is compiled from genuine package source, CoreRP/URP use declarations only, with the editor-specific declarations additionally checked against the exact two files above. Neither import nor stripping nor physical Android behavior follows automatically from this static compile.

## Night integration compile-only scope

The Editor mode exercises the same runtime files with UNITY_EDITOR enabled. The Linux Server kit lacks UnityEditor. EditorRuntimeAdapter.cs only declares the AssetDatabase and IPreprocessBuildWithReport surface needed to typecheck Vl10Audio60.cs. This neither executes preflight nor compiles Assets/Editor, and is not a substitute for Unity import, player build or IL2CPP. Never place these declarations under Assets.
The light setup uses URP [camera depth override](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/api/UnityEngine.Rendering.Universal.UniversalAdditionalCameraData.html), vignette and exposure plus the float [two-cascade split and shadow biases](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/api/UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset.html). Those are compile declarations. Shader.SetGlobalTexture/SetGlobalFloat and Mesh use the actual managed references.
