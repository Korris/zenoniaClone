using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Lock-target basic attack (Warrior since 2026-11-20, HeroClassDef.LockTargetMelee): every slash locks ONE monster (the one it locked before
    /// while that one lives and stays in reach, else the nearest live monster in reach), turns the hero's 4-way facing to it as the windup starts,
    /// and the blow damages only that monster. The picture (WarriorSlashLightFx) is aimed at it. Runs the same on the offline sim, the zone server
    /// (authority: damage) and the predicting client (facing + picture only; the server decides the hit). A proxy aims its picture at the monster
    /// it most likely swung at (nearest in reach along its replicated facing).
    /// </summary>
    public partial class HeroController
    {
        Monster lockTarget;      // the monster the current / last slash is locked on (null = none in reach: the slash whiffs)
        bool lockAcquired;       // this swing's windup already picked its target
        bool slashConnected;     // this swing's blow found a monster: the picture holds the impact frame (WarriorSlashFeel.HoldMs)

        static readonly List<float> LockDist = new List<float>();
        static readonly List<bool> LockAlive = new List<bool>();

        // Cleave (Warrior 4-hit combo 2026-12-07, ComboHit.Cleave / Rpg.CleaveRules)
        static readonly List<CleaveBody> CleaveBodies = new List<CleaveBody>();
        static readonly List<int> CleavePicks = new List<int>();
        readonly CleaveHitLedger cleaveLedger = new CleaveHitLedger();
        int cleaveAttackId;      // bumps every new swing: the damage dedupe key with the hit index and the monster id
        int connectedStep;       // combo step whose blow connected (the picture's hit-stop length)

        FinisherSkillBonusState finisherBonus; // hit 4 landed -> the next skill within 2 s deals +10 % (Rpg.CleaveRules)

        /// <summary>Extra ms after a skill's cast lock during which its damage still counts for the finisher bonus (delayed strikes / bursts).</summary>
        const float FinisherBonusTailMs = 800f;

        /// <summary>This hero's zone clock (ms), the same on the server and offline.</summary>
        float ZoneNowMs { get { return HomeZone != null ? HomeZone.TimeMs : Time.time * 1000f; } }

        /// <summary>ATK skill damage is rolled from: AtkStat x the finisher bonus while a skill cast right after combo hit 4 deals its damage.</summary>
        public float SkillAtkStat { get { return AtkStat * finisherBonus.SkillMul(ZoneNowMs); } }

        /// <summary>A skill was cast: it takes the armed finisher bonus (once) for its cast lock + a short tail.</summary>
        void TakeFinisherBonus(float castLockMs) { finisherBonus.OnSkillCast(ZoneNowMs, castLockMs + FinisherBonusTailMs); }

        float lockAt = -99f;     // Time.time the lock last landed on a monster (TargetMarker shows it this long after)

        /// <summary>The monster this hero's basic attack is locked on, or null (read by captures / HUD).</summary>
        public Monster LockTarget { get { return lockTarget; } }

        /// <summary>The locked monster while it lives and was struck or picked within `seconds` (TargetMarker), else null.</summary>
        public Monster RecentLockTarget(float seconds)
        {
            Monster m = lockTarget;
            return m != null && !m.IsDying && m.Hp > 0f && Time.time - lockAt <= seconds ? m : null;
        }

        /// <summary>True for a lock-target class (Warrior): AttackChase walks it to an out-of-reach monster.</summary>
        public bool LocksTarget { get { return cls != null && cls.LockTargetMelee; } }

        /// <summary>True for the cleaving combo (Warrior since 2026-12-07): an attack press with no monster near does nothing (no air swings, no chain built).</summary>
        public bool CleavesCombo { get { return cls != null && cls.Hits.Length > 0 && cls.Hits[0].Cleave != null; } }

        /// <summary>The monster a slash started now would lock (sim position, reach shrunk by `margin`), or null = nothing in reach.</summary>
        public Monster LockCandidateInReach(float margin)
        {
            if (!LocksTarget || cls.Hits.Length == 0) return null;
            return PickLockTarget(LockFrom, lockTarget, LockRange(cls.Hits[0]) - margin, -1);
        }

        /// <summary>True when `m` is within the slash's reach (shrunk by `margin`) of the hero's sim position.</summary>
        public bool InLockReach(Monster m, float margin)
        {
            if (!LocksTarget || m == null || cls.Hits.Length == 0) return false;
            Rect b = m.MeleeBody;
            float r = LockRange(cls.Hits[0]) - margin;
            Vector2 f = LockFrom;
            return LockTargetRules.BoxDistSq(f.x, f.y, b.xMin, b.yMin, b.xMax, b.yMax) <= r * r;
        }

        /// <summary>Point of `m`'s melee body nearest `from` (where the sword meets it).</summary>
        public static Vector2 ContactPoint(Monster m, Vector2 from)
        {
            Rect b = m.MeleeBody;
            return new Vector2(Mathf.Clamp(from.x, b.xMin, b.xMax), Mathf.Clamp(from.y, b.yMin, b.yMax));
        }

        /// <summary>Hero chest (sim position), where reach is measured from.</summary>
        public Vector2 ChestPoint { get { return LockFrom; } }

        /// <summary>AttackChase reached `m`: lock it, so the slash it presses next keeps it even when another monster stands nearer.</summary>
        public void SetLockTarget(Monster m) { lockTarget = m; lockAt = Time.time; }

        /// <summary>Hero chest, the point lock distances are measured from (same height as the old cleave box centre).</summary>
        Vector2 LockFrom { get { return new Vector2(x, y + 6f); } }

        float LockRange(ComboHit h) { return h.Reach + LockTargetRules.ReachSlack; }

        /// <summary>Called every sim step after the combo advanced: a new windup picks its target and turns the hero to it.</summary>
        void UpdateLockTarget()
        {
            if (!cls.LockTargetMelee) return;
            if (!combo.IsAttacking || combo.Phase != ComboPhase.Windup) { lockAcquired = false; return; }
            if (lockAcquired) return;
            lockAcquired = true;
            // Let the hammer whoosh lead the hit instead of starting both sounds on contact.
            if (cls.Id == HeroClass.Mechanic && !replaying && NetMode.RendersFx && !DebugCapture.PoseOnly)
                ClassSfx.Swing(cls.Id, 1, false);
            slashConnected = false;
            cleaveAttackId++;
            ComboHit h = combo.CurrentHit;
            if (h == null) return;
            lockTarget = PickLockTarget(LockFrom, lockTarget, LockRange(h), -1);
            if (lockTarget != null) { FaceLockTarget(lockTarget); lockAt = Time.time; }
        }

        void FaceLockTarget(Monster m)
        {
            Vector2 d = m.Feet - new Vector2(x, y); // ground direction (feet to feet): chest to body centre read a monster level with the hero as up-left / up-right
            facing = LockTargetRules.Facing4(d.x, d.y, facing);
        }

        /// <summary>The live monster to strike from `from` within `range` (keeps `locked` while valid). onlyFacing &gt;= 0 = only monsters whose
        /// direction agrees with that 4-way facing (a proxy's picture, where the server already turned the hero).</summary>
        static Monster PickLockTarget(Vector2 from, Monster locked, float range, int onlyFacing)
        {
            IReadOnlyList<Monster> all = Monster.All;
            LockDist.Clear(); LockAlive.Clear();
            int lockedIdx = -1;
            for (int i = 0; i < all.Count; i++)
            {
                Monster m = all[i];
                bool alive = m != null && !m.IsDying && m.Hp > 0f;
                Rect b = alive ? m.MeleeBody : default(Rect); // the painted body edge: the sword has to touch it
                if (alive && onlyFacing >= 0) { Vector2 d = m.Feet - (from - new Vector2(0f, 6f)); alive = LockTargetRules.Facing4(d.x, d.y, onlyFacing) == onlyFacing; }
                LockAlive.Add(alive);
                LockDist.Add(alive ? LockTargetRules.BoxDistSq(from.x, from.y, b.xMin, b.yMin, b.xMax, b.yMax) : float.MaxValue);
                if (alive && (object)m == (object)locked) lockedIdx = i;
            }
            int pick = LockTargetRules.Pick(lockedIdx, LockDist, LockAlive, range);
            return pick >= 0 ? all[pick] : null;
        }

        /// <summary>The blow of a lock slash (combo Hit event): damage to the locked monster, and with a cleave step (Warrior combo) to every other live
        /// monster in the fan toward it (Rpg.CleaveRules: 100 % locked, SideMult others, MaxTargets cap, no push). Authority only; a predicting client
        /// shows the picture and the server decides the hits.</summary>
        void LockStrike(ComboHit h, int step)
        {
            // The target can die or step out between the windup and the blow: pick again (keeps the lock when still valid, else the nearest in reach).
            lockTarget = PickLockTarget(LockFrom, lockTarget, LockRange(h), -1);
            slashConnected = lockTarget != null;
            connectedStep = step;
            if (predicted) { if (!replaying) { PlayLockSlashFx(step, lockTarget); if (slashConnected) LockImpactShake(false, h); } return; } // online: picture now, the server decides the hit
            PlayLockSlashFx(step, lockTarget);
            NetEventBus.AttackStep(this, step, false);
            if (lockTarget == null) return; // whiff: nothing in reach
            float mult = combo.MultiplierFor(step, 1);
            bool anyCrit = false;
            bool fin = h.Cleave != null && step == combo.HitCount && combo.HitCount > 1; // combo hit 4: finisher impact (ring + big sparks) + the short push
            if (h.Cleave == null) anyCrit = StrikeOne(lockTarget, mult, step, false, 0f);
            else
            {
                IReadOnlyList<Monster> all = Monster.All;
                CleaveBodies.Clear();
                int primary = -1;
                for (int i = 0; i < all.Count; i++)
                {
                    Monster m = all[i];
                    bool alive = m != null && !m.IsDying && m.Hp > 0f;
                    Rect b = alive ? m.MeleeBody : default(Rect);
                    CleaveBodies.Add(new CleaveBody(b.xMin, b.yMin, b.xMax, b.yMax, alive));
                    if ((object)m == (object)lockTarget) primary = i;
                }
                Vector2 c = LockFrom, d = ContactPoint(lockTarget, c) - c;
                float aim = d.sqrMagnitude > 1f ? Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg : DirAngle[facing];
                CleaveRules.Select(c.x, c.y, aim, h.Cleave.ArcDeg, h.Cleave.Radius, CleaveBodies, primary, h.Cleave.MaxTargets, CleavePicks);
                for (int k = 0; k < CleavePicks.Count; k++)
                {
                    Monster m = all[CleavePicks[k]];
                    if (!cleaveLedger.TryClaim(cleaveAttackId, step, m.NetId != 0 ? m.NetId : CleavePicks[k] + 0x10000)) continue; // one payout per attack + hit + target
                    anyCrit |= StrikeOne(m, mult * CleaveRules.Share(k == 0, h.Cleave.SideMult), step, fin && k == 0, h.Knockback);
                }
                if (step == combo.HitCount) finisherBonus.Arm(ZoneNowMs); // hit 4 landed: the next skill within 2 s deals +10 %
            }
            if (NetMode.RendersFx) ClassSfx.MeleeHit(cls.Id, anyCrit);
            LockImpactShake(anyCrit, h);
            // No global GameClock freeze (22/11 V2): the hit-stop is the picture holding the impact frame (WarriorSlashFeel.HoldMsFor, inside the
            // cycle, HeroController.Animation.cs); the monster flashes WarriorSlashFeel.FlashMs (Monster.Visuals.cs).
        }

        /// <summary>One lock / cleave hit on `m` (crit rolled per monster). `finisher` = the finisher impact on this monster (combo hit 4, the locked
        /// one only); `knockback` = ComboHit.Knockback, pushed away from the hero's chest (combo hit 4 only, 0 elsewhere; 08/12 combo feel pass,
        /// like the unityorigin finisher push but short: about 6 units, the monster stays inside the next chain's reach). Returns true on a crit.</summary>
        bool StrikeOne(Monster m, float mult, int step, bool finisher, float knockback)
        {
            bool crit = Random.value < CritChance + CritBonus;
            int dmg = CombatMath.Damage(AtkStat, mult * (crit ? 1.6f : 1f), m.Def);
            Vector2 push = Vector2.zero;
            if (knockback > 0f)
            {
                Vector2 d = m.Feet - new Vector2(x, y);
                push = (d.sqrMagnitude > 0.01f ? d.normalized : (Vector2)DirVec[facing]) * knockback;
            }
            m.TakeHit(dmg, push, crit, finisher, false, this);
            return crit;
        }

        /// <summary>Camera kick on this player's own connecting slash (1.8-2.2 px, 75-85 ms; was trauma 0.05, invisible).</summary>
        void LockImpactShake(bool crit, ComboHit h)
        {
            if (!NetMode.RendersFx || (object)this != (object)LocalPlayer.Hero) return;
            if (h != null && h.Cleave != null) { CameraFollow.Kick(h.Cleave.ShakePx * (crit ? 1.2f : 1f), h.Cleave.ShakeMs); return; } // combo: per-hit kick, hit 4 the big one
            CameraFollow.Kick(crit ? WarriorSlashFeel.CritShakePx : WarriorSlashFeel.ShakePx, crit ? WarriorSlashFeel.CritShakeMs : WarriorSlashFeel.ShakeMs);
        }

        /// <summary>Slash picture of this hero's lock slash toward `target` (null = straight along the facing).</summary>
        void PlayLockSlashFx(int step, Monster target, bool fromNetwork = false)
        {
            if (!NetMode.RendersFx) return;
            // Remote attacks only receive the strike event. Local hammers already played during windup.
            if (cls.Id == HeroClass.Mechanic && !fromNetwork) return;
            Vector2 feet = new Vector2(x, y);
            float angle = DirAngle[facing];
            float dist = 0f;
            if (target != null)
            {
                // Aim at the contact point (the body edge nearest the chest) and land the crescent there, not at the monster's centre (big bosses).
                Vector2 c = LockFrom, hit = ContactPoint(target, c);
                Vector2 d = hit - c;
                if (d.sqrMagnitude > 1f) angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                else { Vector2 g = target.Feet - feet; if (g.sqrMagnitude > 1f) angle = Mathf.Atan2(g.y, g.x) * Mathf.Rad2Deg; }
                dist = Mathf.Max(1f, d.magnitude);
            }
            HeroFx.LockSlash(cls, feet, angle, dist, view != null ? view.FigureScale : 1f, this, step);
        }

        /// <summary>Proxy / replay picture of a lock slash: aim at the monster in reach along the replicated facing.</summary>
        void PlayLockSlashFxFromFacing(int step, int facingDir)
        {
            ComboHit h = cls.Hits[step - 1];
            Monster m = PickLockTarget(new Vector2(x, y + 6f), lockTarget, LockRange(h), facingDir & 3);
            lockTarget = m;
            int keep = facing;
            facing = facingDir & 3;
            PlayLockSlashFx(step, m, fromNetwork: true);
            facing = keep;
        }
    }
}
