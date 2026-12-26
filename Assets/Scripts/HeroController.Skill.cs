using UnityEngine;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill casting of the hero: the 8 tree skills of its class (SkillTable). TryCastSkill(index) checks learned / cooldown / MP / cast lock, asks the
    /// SkillExecutor to run the skill (it refuses when a needed target is missing, which costs nothing), then charges MP, starts the cooldown and
    /// roots the hero for the skill's cast lock. Offline, on the server and on the host this is the rule; the online owner predicts only the skills
    /// SkillPrediction allows and takes the rest from the server (SkillCast event + OwnerSim).
    /// </summary>
    public partial class HeroController
    {
        const float MpRegenPerSecond = 2.2f;
        readonly SkillCooldowns cds = new SkillCooldowns();
        float castLeft, castTotal;
        int castSkill;
        /// <summary>Server: sequence of the input frame being simulated for a remote player (the cast salt every side agrees on).</summary>
        public System.Func<uint> InputSeq;
        /// <summary>Ground skills: the point carried by the input frame being simulated (zone server: the client's frame; predicting client: its own
        /// frame). Null func = the local offline hero, which asks GroundAimInput. A null point = auto pick (SkillGroundAim).</summary>
        public System.Func<Vector2?> InputGroundAim;
        /// <summary>Successful casts since spawn (server stats).</summary>
        public int SkillCasts { get; private set; }
        float mp { get { return rpg.Mp; } set { rpg.Mp = value; } }

        public float Mp { get { return mp; } }
        public float MaxMp { get { return rpg.MaxMp; } }
        public bool IsCasting { get { return castLeft > 0f; } }
        /// <summary>Skill the L key / bots / debug tools cast: the first magazine slot, else the lowest learned skill; -1 when nothing is learned.</summary>
        public int PrimarySkillIndex
        {
            get
            {
                int first = rpg.Loadout[0];
                if (first >= 0 && rpg.Skills[first] > 0) return first;
                for (int i = 0; i < SkillDef.PerClass; i++) if (rpg.Skills[i] > 0) return i;
                return -1;
            }
        }
        public float SkillCooldownLeftMs { get { return SkillCdLeftMs(PrimarySkillIndex); } }
        public float SkillCdLeftMs(int index) { return cds.LeftMs(index); }
        public bool AnySkillCooldown { get { for (int i = 0; i <= FortuneMachine.Slot; i++) if (cds.LeftMs(i) > 0f) return true; return false; } }
        public bool PredictsSkillFx(int index) { return SkillPrediction.Predicts(SkillTable.Get(rpg.ClassId, index)); }

        void ResetSkillState() { cds.Reset(); castLeft = 0f; castSkill = 0; }

        /// <summary>Gives the hero i-frames for at least `ms` (Shadow Step).</summary>
        public void AddInvuln(float ms) { invuln = Mathf.Max(invuln, ms); }

        /// <summary>Tree skill whose key went down this step (Skill1..Skill8), the L / bot alias counting as the primary skill; -1 when none.</summary>
        int PressedSkill()
        {
            for (int i = 0; i < SkillDef.PerClass; i++) if (Pressed(GameKey.Skill1 + i)) return i;
            if(rpg.ClassId=="mechanic" && Pressed(GameKey.Skill9)) return FortuneMachine.Slot;
            return Pressed(GameKey.Skill) ? PrimarySkillIndex : -1;
        }

        /// <summary>Casts the primary skill (L key, bots, debug capture).</summary>
        public bool TryCastSkill() { int i = PrimarySkillIndex; return i >= 0 && TryCastSkill(i); }

        /// <summary>Starts tree skill `index` (0-7) when learned, off cooldown, affordable and not busy. Returns true when cast.</summary>
        public bool TryCastSkill(int index)
        {
            SkillDef def = SkillTable.Get(rpg.ClassId, index);
            if (def == null || dead || castLeft > 0f || dashLeft > 0f) return false;
            int rank = index==FortuneMachine.Slot ? 1 : rpg.Skills[index];
            if (rank <= 0) { SkillCastFeedback.Refused(this, def, SkillCastFeedback.Reason.NotLearned); return false; }
            if (!cds.Ready(index)) return false;
            // After-cast delay (Ragnarok-style cast bar): the previous skill is still in use. The server's own replayed cast is never refused here.
            if (!replaying && afterCastLeft > 0f) { SkillCastFeedback.Refused(this, SkillTable.Get(rpg.ClassId, castSkill) ?? def, SkillCastFeedback.Reason.InUse); return false; }
            int cost = SkillCooldowns.DevFreeMp ? 0 : def.MpAt(rank);
            if (mp < cost) { SkillCastFeedback.Refused(this, def, SkillCastFeedback.Reason.NoMp); return false; }
            if (predicted && !SkillPrediction.Predicts(def)) return false; // motion / targeted skills: the server decides, its SkillCast shows it
            int salt = index==FortuneMachine.Slot ? UnityEngine.Random.Range(0,100) : CastSalt();
            Vector2? ground = GroundTargetRules.IsGround(def) ? GroundAimFor(index) : null, used = null;
            // The executor decides first (a skill that needs a target refuses when none is in range) so a refused cast costs nothing.
            FinisherSkillBonusState bonusBefore = finisherBonus;
            TakeFinisherBonus(Mathf.Max(1f, def.CastLockMs)); // Warrior combo: a skill within 2 s of a landed hit 4 deals +10 % (once), before the executor rolls its first hits
            if (!replaying && !SkillExecutor.Cast(this, index, rank, salt, ground, out used)) { finisherBonus = bonusBefore; SkillCastFeedback.Refused(this, def, SkillCastFeedback.Reason.NoTarget); return false; }
            if (HomeZone != null && HomeZone.Pump != null) HomeZone.Pump.Adopt();
            NetEventBus.SkillCast(this, index, rank, salt, used); // viewers replay a Ground skill on the authority's clamped point
            if (!replaying) mp -= cost;
            StampAttack();
            cds.Start(index, SkillCooldowns.CooldownOf(def));
            afterCastLeft = afterCastTotal = SkillCooldowns.DevNone ? 0f : def.AfterCastMs; // no other skill until the cast bar has run
            castLeft = castTotal = Mathf.Max(1f, def.CastLockMs);
            castSkill = index;
            if (!replaying) SkillCasts++;
            combo.Reset();
            animTimer = 0f;
            return true;
        }

        /// <summary>The point picked for Ground skill `index`: the input frame's (server / predicting client), else the local aim (offline). Null = auto.</summary>
        Vector2? GroundAimFor(int index)
        {
            if (InputGroundAim != null) return InputGroundAim();
            return this == LocalPlayer.Hero ? GroundAimInput.Take(index) : null;
        }

        /// <summary>The cast's identity on every side: the input step that pressed the key (low 16 bits), so rain drops land on the same points.</summary>
        int CastSalt()
        {
            if (predicted) return (int)(predictor.Seq & 0xFFFF);
            return InputSeq != null ? (int)(InputSeq() & 0xFFFF) : Time.frameCount & 0xFFFF;
        }

        /// <summary>Regen + cooldown ticks; returns true while the hero is rooted by a cast (no movement / attacks this step).</summary>
        bool TickSkill(float dt, float dtMs)
        {
            if (!predicted) mp = Mathf.Min(MaxMp, mp + MpRegenPerSecond * dt);
            cds.Tick(dtMs);
            if (afterCastLeft > 0f) afterCastLeft = Mathf.Max(0f, afterCastLeft - dtMs);
            if (castLeft <= 0f) return false;
            castLeft = Mathf.Max(0f, castLeft - dtMs);
            moving = false;
            return true;
        }

        /// <summary>Cast pose: the class's overhead attack frames stretched over the root time.</summary>
        bool CastPose(out string anim, out int frame)
        {
            anim = "attack3";
            frame = 0;
            if (castLeft <= 0f) return false;

            // Use the second combo pose when a cast frame is unavailable.
            if (!view.HasAnim(anim, facing) && cls.ComboAnims != null && cls.ComboAnims.Length > 1) anim = cls.ComboAnims[1];
            frame = ByProgress(Mathf.Max(1, view.FrameCount(anim, facing)), 1f - castLeft / castTotal);
            return true;
        }

        /// <summary>After-cast delay (SkillDef.AfterCastMs, user 19/12/2026): ms left before another skill can be cast; the hero may walk / attack.
        /// Its own timer, not the cooldown slots (the hotbar must not grey every skill); travels in OwnerSim.AfterCastLeft.</summary>
        float afterCastLeft, afterCastTotal;

        /// <summary>The cast bar (HeroController.CastBar.cs): ms left of the after-cast delay and its full length. False when none runs. A hero
        /// restored from the server without a local cast takes the first value it sees as the length.</summary>
        public bool AfterCastDelay(out float leftMs, out float totalMs)
        {
            leftMs = afterCastLeft;
            if (leftMs <= 0f) { afterCastTotal = 0f; totalMs = 0f; return false; }
            if (leftMs > afterCastTotal) afterCastTotal = leftMs;
            totalMs = afterCastTotal;
            return true;
        }

        /// <summary>Client: the server's cooldowns for the local hero (SelfState); the predicting hero keeps its own sim copy instead.</summary>
        void ApplySelfCooldowns(ushort[] ms)
        {
            if (ms == null) return;
            for (int i = 0; i < SkillCooldowns.Slots && i < ms.Length; i++) cds.Start(i, ms[i]);
        }

        /// <summary>Server -> SelfState: remaining cooldown of each skill in ms.</summary>
        public ushort[] SkillCooldownsMs()
        {
            var ms = new ushort[SkillCooldowns.Slots];
            for (int i = 0; i < ms.Length; i++) ms[i] = (ushort)Mathf.Clamp(Mathf.CeilToInt(cds.LeftMs(i)), 0, 65535);
            return ms;
        }
    }
}
