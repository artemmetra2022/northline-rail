using System;
namespace RailSim
{
    // One projected patch in screen coordinates. Axes are half-vectors from
    // the projected physical grip/key, not a FOV estimate around world X/Y.
    internal struct DeskPatch30
    {
        public float X,Y,HX,HY,VX,VY,EdgeX,EdgeY,MinSpan;
        public static bool Create(float x,float y,float hx,float hy,float vx,float vy,float scale,out DeskPatch30 p)
        {
            p=default;if(!(scale>0)||float.IsNaN(x+y+hx+hy+vx+vy))return false;
            float w=(float)Math.Sqrt(hx*hx+hy*hy),h=(float)Math.Sqrt(vx*vx+vy*vy);if(w<.2f||h<.2f)return false;
            float sine=Math.Abs(hx*vy-hy*vx)/(w*h);
            if(sine<.14f)return false;   // edge-on geometry is not offered as a control
            float floor=22f*scale;
            // Width and height normal to the opposite axis both remain >=44 design units.
            float wx=Math.Max(1f,floor/(w*sine)),hyScale=Math.Max(1f,floor/(h*sine));
            p=new DeskPatch30{X=x,Y=y,HX=hx*wx,HY=hy*wx,VX=vx*hyScale,VY=vy*hyScale,
                EdgeX=Math.Abs(hx*wx)+Math.Abs(vx*hyScale),EdgeY=Math.Abs(hy*wx)+Math.Abs(vy*hyScale),
                MinSpan=2*Math.Min(w*wx*sine,h*hyScale*sine)/scale};
            return true;
        }
        public float Cost(float x,float y)
        {
            float dx=x-X,dy=y-Y,det=HX*VY-HY*VX;
            if(det==0)return float.MaxValue;
            float u=(dx*VY-dy*VX)/det,v=(HX*dy-HY*dx)/det;
            float a=Math.Abs(u),b=Math.Abs(v);return Math.Max(a,b)+.0001f*(a+b);
        }
    }
}
