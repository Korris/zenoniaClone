namespace ZenoniaProto.Rpg
{
    // A fixed-rank bonus action, independent of the eight saved tree/loadout slots.
    public static class FortuneMachine
    {
        public const int Slot=8;
        public const int SpinMs=375, StopMs=1250, FireMs=1750, ImpactMs=1850, EndMs=3313;
        public const float SecondsPerMs=.0008f;
        public const string Id="mechanic.fortune-machine";
        public static int Result(int roll)
        {
            if(roll<0 || roll>=100) throw new System.ArgumentOutOfRangeException(nameof(roll));
            return roll<35?0:roll<70?1:roll<90?2:roll<98?3:4;
        }
        static readonly int[] values={100,200,400,600,1000};
        public static int Percent(int result) => values[result];
    }

    public static partial class SkillTable
    {
        public static readonly SkillDef Fortune=Def("mechanic",FortuneMachine.Slot,"Fortune Machine",1,30,30f,
            SkillTargeting.Ground,Fx(Strike(AreaShape.Circle,200f,radius:3.5f,range:7f,atMs:FortuneMachine.ImpactMs)),
            lockMs:300,castRange:7f);
    }
}
