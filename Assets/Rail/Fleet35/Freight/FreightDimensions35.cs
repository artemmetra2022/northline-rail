using System;
namespace RailSim
{
    internal static class FreightDimensions35
    {
        internal readonly struct Data
        {
            public readonly float Length,Radius,HalfBase;
            public readonly float[] Offsets;
            public Data(float l,float r,float b,float[] o){Length=l;Radius=r;HalfBase=b;Offsets=o;}
        }
        internal static Data Profile(string key)
        {
            if(key=="Tank")return new Data(12.5f,0.468f,3.83545512f,new[]{0.92534596f,-0.92534596f,0.92534524f,-0.92534524f});
            if(key=="Gondola")return new Data(13.42f,0.466f,4.23932164f,new[]{0.82631157f,-0.82631157f,0.82631157f,-0.82631157f});
            char code=key=="Box-11-270"?'B':key=="Gondola-12-7023-02"?'N':key=="Hopper-19-4109-01"?'P':
                key=="TCL-1"||key=="TCL-4"?'A':'?';
            if(code!='?')return new Data(FleetProfile36.CarPitch(code),.46f,code=='B'?5f:code=='P'?5.206f:code=='N'?4.325f:3.8485f,
                new[]{.925f,-.925f,.925f,-.925f});
            throw new ArgumentOutOfRangeException(nameof(key),"Unknown private freight model");
        }
    }
}
