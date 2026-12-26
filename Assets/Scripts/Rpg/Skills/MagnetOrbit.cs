namespace ZenoniaProto.Rpg
{
    public static class MagnetOrbit
    {
        public const int StartMs = 450, DurationMs = 1500, ImpactMs = StartMs + DurationMs;

        // Absolute phase keeps all targets on the same accelerating clock, even on late entry.
        public static float Turns(float p) => 2.5f * p * (.3f + .7f * p);

        public static float Radius(float distance, float local)
        {
            float open = System.Math.Min(1f, local * 5f);
            float wide = distance + System.Math.Max(0f, 18f - distance) * open * (2f - open);
            return wide + (7f - wide) * local * local * local;
        }
    }
}
