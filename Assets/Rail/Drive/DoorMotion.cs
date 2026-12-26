using System;

namespace RailSim
{
    // Game plug-slide linkage, not a factory kinematics specification.
    // 0 = flush; 1 = open. Tiny offsets de-synchronise the four coaches.
    public static class DoorMotion
    {
        public const float PlugMetres = .24f;
        public const float SlideMetres = 1.075f;
        static float Unit(float x) => Math.Max(0f, Math.Min(1f, x));
        static float Ease(float x) { x = Unit(x); return x*x*(3f-2f*x); }
        public static void Travel(float global, int coachIndex, bool rear, out float plug, out float slide)
        {
            float delay = .022f * (coachIndex - 1) + (rear ? .012f : 0f);
            float local = Unit((global - delay) / .915f);
            plug = PlugMetres * Ease(local / .26f);
            slide = SlideMetres * Ease((local - .26f) / .74f);
        }
    }
}
