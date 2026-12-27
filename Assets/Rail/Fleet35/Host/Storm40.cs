using UnityEngine;

namespace RailSim
{
    public sealed partial class NorthLine
    {
        WeatherSnapshot beforeStorm;
        AudioSource thunder;
        AudioClip rumble;
        float nextFlash,thunderDue,lastFlash;
        internal bool InStorm40 {get;private set;}

        internal void BeginStorm40()
        {
            beforeStorm=atmosphere.Snapshot();
            var c=Conditions;c.Hour=DayPart.Night;c.Sky=WeatherKind.Rain;c.HeadOff=false;
            atmosphere.Set(c,true);InStorm40=true;
            nextFlash=5;lastFlash=-10;thunderDue=float.PositiveInfinity;
            thunder=gameObject.AddComponent<AudioSource>();thunder.playOnAwake=false;
            thunder.spatialBlend=0;
            // A short impulse followed by overlapping, low-passed noise tails.
            const int rate=16000;
            var noise=new System.Random(7645);
            var samples=new float[rate*4];
            float low=0,deep=0;
            for(int i=0;i<samples.Length;i++){
                float t=i/(float)rate;
                low+=((float)noise.NextDouble()*2-1-low)*.16f;deep+=(low-deep)*.048f;
                float envelope=Mathf.Clamp01(t*60)*Mathf.Exp(-t*1.1f)*Mathf.Clamp01(4-t);
                float echo=.88f+.28f*Mathf.Cos(13*t)+.18f*Mathf.Cos(23*t);
                samples[i]=Mathf.Clamp((deep*3.1f+low*.54f*Mathf.Exp(-5*t))*envelope*echo,-1,1);
            }
            rumble=AudioClip.Create("Гроза • раскат",samples.Length,1,rate,false);rumble.SetData(samples,0);
            thunder.clip=rumble;
        }
        void StormFrame40(float time,bool running)
        {
            if(!InStorm40)return;
            if(running && time>=nextFlash){
                lastFlash=time;
                float k=Mathf.PerlinNoise(.47f*time,.62f);
                nextFlash=time+11+17*k;thunderDue=time+.8f+2.6f*k;
            }
            float t=time-lastFlash;
            float pulse=Mathf.Clamp01(1-t/.29f);
            sky.Lightning40(running?pulse*pulse:0);
            thunder.volume=RailSoundLevel39.Percent*.007f;
            if(!Sound||!running){if(thunder.isPlaying)thunder.Stop();return;}
            if(time>=thunderDue){
                thunderDue=float.PositiveInfinity;
                thunder.pitch=.92f+.08f*Mathf.Cos(time);thunder.Play();
            }
        }
        internal void EndStorm40()
        {
            if(!InStorm40)return;
            InStorm40=false;
            if(thunder){thunder.Stop();Destroy(thunder);}
            if(rumble)Destroy(rumble);
            atmosphere.Restore(beforeStorm);beforeStorm=default;
            if(sky)sky.Weather(atmosphere.Frame,Conditions,0);
        }
    }
}
