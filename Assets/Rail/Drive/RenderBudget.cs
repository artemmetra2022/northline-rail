namespace RailSim
{
    // Pure policy, shared by Unity and the headless checks. 50 Hz physics is independent.
    public static class RenderBudget
    {
        public static int ValidRate(int requested) => requested == 30 || requested == 120 ? requested : 60;
        public static int NextRate(int current) => current == 30 ? 60 : current == 60 ? 120 : 30;

        // Distance to the nearest point of the car body, not the global scene origin.
        // Separate enter/exit boundaries stop thrashing when panning near a threshold.
        public static int Detail(float metres, int previous, bool ultra)
        {
            float near = ultra ? 42f : 27f, far = ultra ? 100f : 66f;
            float n = previous == 0 ? near + 3f : previous > 0 ? near - 3f : near;
            float f = previous == 2 ? far - 6f : previous >= 0 ? far + 6f : far;
            return metres < n ? 0 : metres < f ? 1 : 2;
        }
    }
}
