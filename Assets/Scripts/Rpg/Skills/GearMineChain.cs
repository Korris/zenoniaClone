namespace ZenoniaProto.Rpg
{
    // Milliseconds relative to cast. A trigger fixes the order even if the first foe dies.
    public sealed class GearMineChain
    {
        public const int Count = 3, Flight = 430, Stagger = 65, Armed = 680, Lifetime = 8000, Gap = 235;
        public int First { get; private set; } = -1;
        public int Fired { get; private set; }
        public int Start { get; private set; }
        public int End => First < 0 ? Lifetime : Start + (Count-1)*Gap;
        public bool Waiting(int now) => First < 0 && now >= Armed && now < Lifetime;
        public void Trigger(int now, int index)
        {
            if (!Waiting(now) || index < 0 || index >= Count) return;
            First = index;
            Start = now;
        }
        public int Pop(int now)
        {
            if (First < 0 || Fired >= Count || now < Start + Fired*Gap) return -1;
            return (First + Fired++) % Count;
        }
    }
}
