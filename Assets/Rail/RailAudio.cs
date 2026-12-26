using UnityEngine;

namespace RailSim
{
    // Procedural loops avoid external samples. Whole cycles over two seconds keep the joint quiet.
    public sealed partial class RailAudio : MonoBehaviour
    {
        const int Rate = 24000;
        const float Cycle = 2 * Mathf.PI;
        AudioSource traction, wheels, air, horn, joints;
        float previousAxle;
        float previousCylinder;

        partial void Init39(ref bool taken);
        partial void Reset39(ref bool taken);
        partial void Horn39(int kind,ref bool taken);
        public void Initialize()
        {
            bool taken=false;Init39(ref taken);if(taken)return;
            traction = Make("Traction", (t,n) => .45f * Mathf.Sin(Cycle*92*t) +
                .22f * Mathf.Sin(Cycle*185*t) + .08f * Mathf.Sin(Cycle*440*t) + .11f*n);
            wheels = Make("Rolling", (t,n) => .75f*n + .12f*Mathf.Sin(Cycle*55*t) + .1f*Mathf.Sin(Cycle*73*t));
            air = Make("Brake valve", (t,n) => n * Mathf.Sin(Cycle*3400*t));
            joints = Make("Rail joints", (t,n) =>
            {
                float phase = t % .16f;
                return t < .32f ? Mathf.Exp(-phase*32) * (.5f*n + .3f*Mathf.Sin(phase*Cycle*98)) : 0;
            }, false);
            horn = Make("Horn", (t,n) =>
            {
                float level = Mathf.SmoothStep(0,1,t*18) * Mathf.SmoothStep(1,0,(t-.82f)*3);
                return level * (.34f*Mathf.Sin(Cycle*330*t) + .29f*Mathf.Sin(Cycle*414*t)
                    + .18f*Mathf.Sin(Cycle*660*t) + .09f*Mathf.Sin(Cycle*990*t));
            }, false);
        }

        AudioSource Make(string title, System.Func<float,float,float> wave, bool loop = true)
        {
            var rng = new System.Random(445);
            var data = new float[Rate * 2];
            float noise = 0;
            for (int i = 0; i < data.Length; ++i)
            {
                noise = .75f * noise + .25f * ((float)rng.NextDouble()*2-1);
                data[i] = wave((float)i/Rate, noise);
            }
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = AudioClip.Create(title, data.Length, 1, Rate, false);
            source.clip.SetData(data, 0);
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = loop ? 0 : .54f;
            if (loop) source.Play();
            return source;
        }

        // Reuse the existing horn clip, never create another sample/voice. On a
        // hold, seek within its steady plateau by 0.5s (integer cycles of all
        // four original partials). A tap plays the pre-existing one-shot.
        bool heldHorn33,fadingHorn33;
        const float HornGain33=.54f;
        void AttackHorn33(){fadingHorn33=false;horn.volume=HornGain33;horn.Play();}
        public void Horn(){bool taken=false;Horn39(0,ref taken);if(taken)return;if(!heldHorn33)AttackHorn33();}
        public void DeskHornBegin33(){bool taken=false;Horn39(1,ref taken);if(taken)return;if(heldHorn33)return;heldHorn33=true;AttackHorn33();}
        public void DeskHornEnd33(bool cancel){
            bool taken=false;Horn39(cancel?3:2,ref taken);if(taken)return;
            if(!heldHorn33)return;heldHorn33=false;
            if(cancel){fadingHorn33=false;horn.Stop();horn.volume=HornGain33;}
            else fadingHorn33=true; // short release ramp, not an extra playback attack
        }
        void SustainHorn33(bool active){
            if(fadingHorn33){
                horn.volume=active?Mathf.MoveTowards(horn.volume,0,Time.unscaledDeltaTime*(HornGain33/.08f)):0;
                if(horn.volume<=.0001f){horn.Stop();fadingHorn33=false;horn.volume=HornGain33;}
            }
            if(!heldHorn33)return;if(!active){DeskHornEnd33(true);return;}
            // Directly preserve the existing fade for one-shot HUD and keyboard horns.
            if(!horn.isPlaying){horn.Play();horn.timeSamples=Rate/4;return;}
            int at=horn.timeSamples;
            if(at>=3*Rate/4)horn.timeSamples=Rate/4+(at-3*Rate/4)%(Rate/2);
        }

        public void ResetSound()
        {
            bool taken=false;Reset39(ref taken);if(taken)return;
            heldHorn33=fadingHorn33=false;horn.Stop();horn.volume=HornGain33;
            joints.Stop();
            previousAxle = previousCylinder = 0;
        }

        public void Mix(Trip trip, bool active, bool enclosed)
        {
            float speed = Mathf.Clamp01(trip.Kmh / 125);
            float gain = active ? (enclosed ? .74f : 1f) : 0;
            float delta = Mathf.Abs(trip.Cylinder - previousCylinder);
            previousCylinder = trip.Cylinder;
            traction.pitch = .64f + speed * 1.78f;
            traction.volume = trip.PantographInContact ? gain * (.06f + trip.TractionPower * .26f) : 0;
            wheels.pitch = .76f + speed * .67f;
            wheels.volume = gain * Mathf.Sqrt(speed) * .75f;
            air.volume = Mathf.MoveTowards(air.volume, active && delta > 0 ? .8f : 0, Time.deltaTime*3);
            horn.mute = joints.mute = !active;SustainHorn33(active);
            float axle = Mathf.Floor(trip.Position / 25);
            if (active && axle != previousAxle)
            {
                joints.volume = gain * Mathf.Sqrt(speed) * .65f;
                joints.Play();
            }
            previousAxle = axle;
        }

        void OnDestroy()
        {
            foreach (var source in new[]{traction,wheels,air,horn,joints}) if(source!=null && source.clip!=null) Destroy(source.clip);
        }
    }
}
