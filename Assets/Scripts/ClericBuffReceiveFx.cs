namespace ZenoniaProto
{
    public static class ClericBuffReceiveFx
    {
        public static void Receive(HeroController hero, bool atk, float dim)
        {
            if (hero == null || hero.IsDead) return;
            ClericBuffStatusFx.Arrive(hero, atk);
        }

        public static void Clear() { }
    }
}
