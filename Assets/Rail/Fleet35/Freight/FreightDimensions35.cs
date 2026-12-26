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
            throw new ArgumentOutOfRangeException(nameof(key),"Unknown private freight model");
        }
    }
}
