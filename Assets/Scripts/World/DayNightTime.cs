namespace ZenoniaProto
{
    /// <summary>Day/night progression is disabled. The world stays at the neutral noon grade.</summary>
    public static class DayNightTime
    {
        public static bool Off { get { return true; } }
        public static double Hour { get { return 12.0; } }

        // Kept for existing callers; time controls no longer change the world.
        public static void Nudge(double hours) { }
        public static void ResetToShared() { }
    }
}
