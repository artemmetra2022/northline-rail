using UnityEngine;
namespace RailSim {internal static class Ep20Catalog39 {internal static Vector3 Pivot(string role){switch(role){case "Shell": return new Vector3(0f,0f,0f);case "Pointer0": return new Vector3(0.2969999f,1.1398306f,0.7538598f);case "Pointer1": return new Vector3(0.6029999f,1.1398306f,0.7538598f);case "Pointer2": return new Vector3(1.0609999f,1.182659f,0.7733206f);case "Pointer3": return new Vector3(1.1649999f,1.0602708f,0.7238726f);case "Pointer4": return new Vector3(-0.65f,1.12685f,0.7486153f);case "Power": return new Vector3(0.515f,0.97f,0.513f);case "Brake": return new Vector3(1.054f,0.97f,0.513f);case "Horn": return new Vector3(0.13f,0.96f,0.62f);case "Whistle": return new Vector3(0.192f,0.96f,0.62f);case "Emergency": return new Vector3(0.126f,0.99f,0.339f);case "Dome": return new Vector3(0.254f,0.96f,0.62f);case "Head": return new Vector3(0.316f,0.96f,0.62f);case "Open": return new Vector3(1.214f,0.944f,0.42f);case "Close": return new Vector3(1.214f,0.944f,0.499f);case "Sweep": return new Vector3(1.214f,0.944f,0.578f);case "Panto": return new Vector3(1.214f,0.944f,0.657f);default:throw new System.ArgumentException(role);}}
internal static Material[] Palette(){return new Material[]{
Finish("364459",new Color(0.199264f,0.2590922f,0.3469742f),0f,0.5f,false),
Finish("ccdade",new Color(0.8048413f,0.8587816f,0.8741394f),0f,0.5f,false),
Finish("7795b4",new Color(0.4696166f,0.5896807f,0.7116381f),0f,0.5f,false),
Finish("191e27",new Color(0.0705169f,0.0933492f,0.1336832f),0f,0.5f,false),
Finish("a8b5c3",new Color(0.6646547f,0.7155414f,0.7700033f),0.65f,0.5f,false),
Finish("+edfaff",new Color(0.9315292f,0.981022f,1f),0f,0.5f,true),
Finish("233d68",new Color(0.115865f,0.2293215f,0.4086652f),0f,0.5f,false),
Finish("253f69",new Color(0.1247941f,0.2378551f,0.4127504f),0f,0.5f,false),
Finish("324e79",new Color(0.1819444f,0.3011864f,0.4776933f),0f,0.5f,false),
Finish("+63ffb2",new Color(0.3881896f,1f,0.7038262f),0f,0.5f,true),
Finish("+ffcb55",new Color(1f,0.8009768f,0.3303819f),0f,0.5f,true),
Finish("bf2821",new Color(0.754477f,0.1381133f,0.1068931f),0f,0.5f,false),
Finish("faf6e9",new Color(0.981022f,0.9658168f,0.9162556f),0f,0.5f,false),
Finish("08182f",new Color(0.0063631f,0.0659069f,0.1688792f),0f,0.5f,false),
Finish("203d57",new Color(0.1023904f,0.2293215f,0.338686f),0f,0.5f,false),
Finish("95a6a8",new Color(0.5896807f,0.6567974f,0.6646547f),0f,0.5f,false),
Finish("+ff6245",new Color(1f,0.3840843f,0.2633237f),0f,0.5f,true),
Finish("cb9322",new Color(0.8009768f,0.581744f,0.1113845f),0f,0.5f,false),
Finish("e7e5d7",new Color(0.9086107f,0.9009602f,0.8472479f),0f,0.5f,false),
Finish("5d996b",new Color(0.3635044f,0.6055278f,0.420911f),0f,0.5f,false),
};}static Material Finish(string n,Color c,float metal,float smooth,bool lit){var m=Art.Surface("ЭП20 • "+n,c,metal,smooth);m.enableInstancing=true;if(lit){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c.linear*.65f);}return m;}}}