using UnityEngine;
namespace RailSim {internal static class Ep20Catalog39 {internal static Vector3 Pivot(string role){switch(role){
    case "Shell": return new Vector3(0f,0f,0f);
    case "Power": return new Vector3(0.51499999f,0.97000003f,0.51300001f);
    case "Brake": return new Vector3(1.054f,0.97000003f,0.51300001f);
    case "Horn": return new Vector3(0.13f,0.95999998f,0.62f);
    case "Whistle": return new Vector3(0.192f,0.95999998f,0.62f);
    case "Dome": return new Vector3(0.25400001f,0.95999998f,0.62f);
    case "Head": return new Vector3(0.31600001f,0.95999998f,0.62f);
    case "Emergency": return new Vector3(1.215f,0.99300003f,0.361f);
    case "Open": return new Vector3(1.214f,0.94400001f,0.46000001f);
    case "Close": return new Vector3(1.214f,0.94400001f,0.53399998f);
    case "Sweep": return new Vector3(1.214f,0.94400001f,0.60799998f);
    case "Panto": return new Vector3(1.214f,0.94400001f,0.68199998f);
    case "Pointer0": return new Vector3(1.0609999f,1.1837829f,0.77053903f);
    case "Pointer1": return new Vector3(0.60299993f,1.1398306f,0.75385978f);
    case "Pointer2": return new Vector3(1.0609999f,1.182659f,0.77332057f);
    case "Pointer3": return new Vector3(1.1649999f,1.0602708f,0.72387256f);
    case "Pointer4": return new Vector3(-0.64999998f,1.12685f,0.74861529f);
    default:throw new System.ArgumentException(role);}}
internal static Material[] Palette(){return new Material[]{
Finish("243346",new Color(0.12033472f,0.1862848f,0.26755009f),0f,0.5f,false),
Finish("ccdade",new Color(0.80484127f,0.85878161f,0.87413935f),0f,0.5f,false),
Finish("536c83",new Color(0.32206151f,0.42498655f,0.51791385f),0f,0.5f,false),
Finish("10151d",new Color(0.029237355f,0.051977304f,0.088809905f),0f,0.5f,false),
Finish("a8b5c3",new Color(0.66465465f,0.71554141f,0.77000332f),0.64999998f,0.5f,false),
Finish("+d6eeff",new Color(0.84340036f,0.93534423f,1f),0f,0.5f,true),
Finish("233d68",new Color(0.11586496f,0.22932146f,0.40866522f),0f,0.5f,false),
Finish("253f69",new Color(0.12479414f,0.23785511f,0.41275038f),0f,0.5f,false),
Finish("324e79",new Color(0.18194441f,0.30118641f,0.47769328f),0f,0.5f,false),
Finish("+edfaff",new Color(0.93152921f,0.98102197f,1f),0f,0.5f,true),
Finish("+63ffb2",new Color(0.38818959f,1f,0.70382615f),0f,0.5f,true),
Finish("+ffcb55",new Color(1f,0.80097681f,0.3303819f),0f,0.5f,true),
Finish("+06162e",new Color(0.0033791453f,0.056637838f,0.16450882f),0f,0.5f,true),
Finish("+ffc646",new Color(1f,0.78163054f,0.26755009f),0f,0.5f,true),
Finish("364362",new Color(0.19926402f,0.25485549f,0.38408425f),0f,0.5f,false),
Finish("203d57",new Color(0.10239035f,0.22932146f,0.33868598f),0f,0.5f,false),
Finish("+ff6245",new Color(1f,0.38408425f,0.26332369f),0f,0.5f,true),
Finish("191e27",new Color(0.070516928f,0.093349166f,0.13368318f),0f,0.5f,false),
Finish("bf2821",new Color(0.75447705f,0.13811334f,0.10689312f),0f,0.5f,false),
Finish("293846",new Color(0.14253429f,0.2078833f,0.26755009f),0f,0.5f,false),
Finish("334759",new Color(0.1862848f,0.27177146f,0.34697416f),0f,0.5f,false),
Finish("ccd2ce",new Color(0.80484127f,0.82799514f,0.81256543f),0f,0.5f,false),
Finish("93afbb",new Color(0.58174398f,0.69209445f,0.73892371f),0f,0.5f,false),
Finish("+c7e9ae",new Color(0.78550304f,0.91625564f,0.68818016f),0f,0.5f,true),
Finish("969ea0",new Color(0.59364581f,0.62528822f,0.63317772f),0f,0.5f,false),
Finish("+ddd8b3",new Color(0.8703021f,0.85109396f,0.70773306f),0f,0.5f,true),
Finish("164265",new Color(0.056637838f,0.25061353f,0.39638994f),0f,0.5f,false),
Finish("+22cdf6",new Color(0.11138454f,0.80870413f,0.96581681f),0f,0.5f,true),
Finish("cb9322",new Color(0.80097681f,0.58174398f,0.11138454f),0f,0.5f,false),
Finish("e7e5d7",new Color(0.90861069f,0.90096021f,0.84724789f),0f,0.5f,false),
Finish("5d996b",new Color(0.36350438f,0.60552782f,0.42091101f),0f,0.5f,false),
Finish("f4b52d",new Color(0.95820649f,0.71554141f,0.16013056f),0f,0.5f,false),
};}static Material Finish(string n,Color c,float metal,float smooth,bool lit){var m=Art.Surface("ЭП20 • "+n,c,metal,smooth);m.enableInstancing=true;if(lit){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c.linear*.65f);}return m;}}}
