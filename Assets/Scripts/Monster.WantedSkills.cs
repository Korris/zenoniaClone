using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Authority-only skill AI of a Wanted Boss (docs/wanted-boss-skills-design.md): Monster.Ai.cs's Chase state calls TryBeginWantedSkill before
    /// its plain-attack windup check; once a skill is picked the boss stands still through State.Telegraph (shape locked, everyone warned) and
    /// State.Execute (the hit lands, then a few seconds of plain attacks follow before the next skill may start -- WantedSkillClock.SkillGapMs).
    /// Only wanted bosses carry this (Monster.Ai.cs gates every call on def.IsWanted); it never runs on a client proxy (Think is authority-only).
    /// </summary>
    public partial class Monster
    {
        const float ExecuteMs = 350f; // impact / follow-through window before the boss resumes chasing
        static readonly Vector2[] WantedFacingVec = { new Vector2(0f, -1f), new Vector2(0f, 1f), new Vector2(-1f, 0f), new Vector2(1f, 0f) };

        readonly WantedSkillClock wantedClock = new WantedSkillClock();
        WantedSkillDef[] wantedTable;
        WantedSkillDef pendingSkill;
        readonly List<WantedShapeInstance> pendingShapes = new List<WantedShapeInstance>(5);

        /// <summary>True once below 30 % hp (WantedSkillClock.EnrageHpFraction): the warning-enraged icon and the client's own display hook read it.</summary>
        public bool WantedEnraged { get { return def.UsesSkills && hp / def.Hp < WantedSkillClock.EnrageHpFraction; } }
        /// <summary>Debug capture only (Tools/wanted-boss-test.ps1): true while this wanted boss is telegraphing a skill.</summary>
        public bool IsWantedTelegraphing { get { return state == State.Telegraph; } }

        /// <summary>Runs the boss skill AI (event bosses and MonsterDef.SkillBoss map bosses): the HUD boss bars show its cast and enraged state.</summary>
        public bool UsesSkills { get { return def.UsesSkills; } }

        void TickWantedSkills(float dtMs) { wantedClock.Tick(dtMs); }

        /// <summary>Chase: picks a ready skill (none ready = the plain attack cycle keeps going), locks its shape(s) and enters Telegraph.</summary>
        bool TryBeginWantedSkill()
        {
            if (wantedTable == null) wantedTable = WantedSkillTable.For(def.Sheet);
            if (wantedTable == null) return false;
            int pick = WantedSkillPicker.Pick(wantedTable, wantedClock, hp / def.Hp, Random.value);
            int forced = BossFacingLog.ForceSkill; // capture hook (env ZENONIA_FORCE_SKILL): one skill on repeat, any HP phase
            if (forced >= 0 && forced < wantedTable.Length) pick = wantedClock.GapLeft <= 0f && wantedClock.CooldownLeft[wantedTable[forced].Id] <= 0f ? forced : -1;
            if (pick < 0) return false;
            // Capture hook (env ZENONIA_PREFER_DRAIN=1, Monster.FacingLog.cs): Venom Drain whenever it is ready and has a victim, so a playtest
            // shows the tethers within a minute instead of by luck.
            if (BossFacingLog.PreferDrain)
                for (int i = 0; i < wantedTable.Length; i++)
                    if (wantedTable[i].DrainPoisoned && wantedClock.CooldownLeft[wantedTable[i].Id] <= 0f && AnyPoisonedInside(wantedTable[i], Feet)) pick = i;
            WantedSkillDef skill = wantedTable[pick];
            if (!LockWantedShapes(skill)) return false;
            pendingSkill = skill;
            wantedClock.OnSkillUsed(skill, WantedEnraged ? def.EnrageRate : 1f); // Awakening: below 30 % the gaps are shorter (MonsterDef.EnrageRate, 1 for every other boss)
            Enter(State.Telegraph, skill.TelegraphMs);
            BroadcastWantedTelegraph(skill);
            return true;
        }

        /// <summary>Resolves the skill's shape(s) now (hero positions, boss facing): locked for the whole telegraph. False = skip this pick
        /// without spending its cooldown (an OnPlayers skill with nobody alive to target).</summary>
        bool LockWantedShapes(WantedSkillDef skill)
        {
            pendingShapes.Clear();
            if (skill.OnPlayers)
            {
                IReadOnlyList<HeroController> all = homeZone != null ? homeZone.Heroes.All : null;
                if (all == null) return false;
                var alive = new List<HeroController>(all.Count);
                for (int i = 0; i < all.Count; i++) if (all[i] != null && !all[i].IsDead) alive.Add(all[i]);
                if (alive.Count == 0) return false;
                int take = Mathf.Min(skill.Count, alive.Count);
                for (int i = 0; i < take; i++)
                {
                    int j = i + Random.Range(0, alive.Count - i);
                    (alive[i], alive[j]) = (alive[j], alive[i]);
                    Vector2 p = alive[i].Position;
                    pendingShapes.Add(new WantedShapeInstance { OriginX = p.x, OriginY = p.y });
                }
                // ScatterTiles (Rain of Judgement): fewer heroes than circles -> the rest fall round the targeted heroes, on walkable ground
                for (int k = take; skill.ScatterTiles > 0f && k < skill.Count; k++)
                {
                    Vector2 c = alive[Random.Range(0, take)].Position;
                    Vector2 p = c;
                    for (int tries = 0; tries < 6; tries++)
                    {
                        Vector2 q = c + Random.insideUnitCircle.normalized * Random.Range(1.2f, skill.ScatterTiles) * WantedSkillArea.TileUnits;
                        if (homeZone == null || homeZone.Map == null || !homeZone.Map.IsSolidTile(Mathf.FloorToInt(q.x / WantedSkillArea.TileUnits), homeZone.Map.Height - 1 - Mathf.FloorToInt(q.y / WantedSkillArea.TileUnits))) { p = q; break; }
                    }
                    pendingShapes.Add(new WantedShapeInstance { OriginX = p.x, OriginY = p.y });
                }
                return true;
            }
            Vector2 origin = Feet; // "tâm vòng chân boss": the gameplay centre, not the painted body centre
            if (skill.DrainPoisoned)
            {
                if (!AnyPoisonedInside(skill, origin)) return false; // Venom Drain: nobody to drain, keep the cooldown
                HoldPoisonInside(skill, origin);                     // their poison lasts until the strike (WantedVenomDrain.HoldPoisonMs)
            }
            float dirDeg;
            if (skill.Shape == WantedAreaShape.Cone || skill.Shape == WantedAreaShape.Line)
            {
                Vector2 toTarget = target != null && !target.IsDead ? target.Position - origin : Vector2.zero;
                Vector2 dir = toTarget.sqrMagnitude > 1f ? toTarget.normalized : WantedFacingVec[facing];
                FaceTowards(dir, true); // the cone / line aims exactly here: turn now, whatever the hold says
                dirDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            }
            else
            {
                dirDeg = skill.SafeArcCount > 0 ? Random.Range(0f, 360f) : 0f;
                if (skill.PoseSheetSuffix != null && target != null && !target.IsDead && (target.Position - origin).sqrMagnitude > 1f) FaceTowards((target.Position - origin).normalized, true); // a circle has no aim, but its pose sheet must not show the boss's back to the hero
            } // the enrage circle's safe lane(s): a fresh random direction each cast
            pendingShapes.Add(new WantedShapeInstance { OriginX = origin.x, OriginY = origin.y, DirDeg = dirDeg });
            return true;
        }

        /// <summary>Tells every client the locked shape(s) and the server-clock instant the hit lands, so they can draw the countdown themselves.
        /// Same clock as ServerTimeMs / NetClient.ServerNowMs (ZoneHost.ClockMs, shared by every zone so a portal does not jump it).</summary>
        void BroadcastWantedTelegraph(WantedSkillDef skill)
        {
            float nowMs = ZoneHost.Active != null ? (float)ZoneHost.Active.ClockMs : homeZone.TimeMs;
            uint atMs = (uint)nowMs + (uint)skill.TelegraphMs;
            for (int i = 0; i < pendingShapes.Count; i++)
            {
                WantedShapeInstance s = pendingShapes[i];
                NetEventBus.WantedSkillTelegraph(this, skill.Id, new Vector2(s.OriginX, s.OriginY), s.DirDeg, atMs);
                // Offline there is no event bus / client: draw the warning here (same clock: WantedSkillTelegraphFx.ClockMs is the zone's offline)
                if (NetMode.IsOffline && NetMode.RendersFx)
                {
                    ShowWantedTelegraph(skill.Id);
                    WantedSkillTelegraphFx.Spawn(def.Sheet, skill.Id, new Vector2(s.OriginX, s.OriginY), s.DirDeg, atMs);
                }
            }
        }

        /// <summary>Telegraph ran out: hits every living hero inside any locked shape, once each.</summary>
        void FireWantedSkill()
        {
            WantedSkillDef skill = pendingSkill;
            pendingSkill = null;
            if (skill == null || homeZone == null || skill.Transition) return; // a phase change hits nobody
            IReadOnlyList<HeroController> all = homeZone.Heroes.All;
            float drained = 0f;
            int victims = 0;
            for (int i = 0; i < all.Count; i++)
            {
                HeroController h = all[i];
                if (h == null || h.IsDead) continue;
                Vector2 p = h.Position;
                bool inside = false;
                for (int s = 0; s < pendingShapes.Count && !inside; s++) inside = WantedSkillArea.Hits(skill, pendingShapes[s], p.x, p.y);
                // Venom Drain picks its victims at the strike instant (ChatGPT V1): poisoned and still inside; everyone else is untouched.
                if (WantedVenomDrain.Hits(skill, inside, h.PoisonMsLeft > 0f)) { victims++; drained += h.TakeWantedSkillHit(Feet, def.Atk, skill); }
            }
            float heal = WantedVenomDrain.Heal(skill, drained, def.Hp);
            if (heal > 0f && !IsDying) hp = Mathf.Min(def.Hp, hp + heal);
            if (skill.DrainPoisoned && BossFacingLog.On) Debug.Log("[venom-drain] " + victims + " poisoned inside, took " + Mathf.RoundToInt(drained) + " hp, boss healed " + Mathf.RoundToInt(heal));
        }

        void HoldPoisonInside(WantedSkillDef skill, Vector2 origin)
        {
            var shape = new WantedShapeInstance { OriginX = origin.x, OriginY = origin.y };
            IReadOnlyList<HeroController> all = homeZone.Heroes.All;
            for (int i = 0; i < all.Count; i++)
            {
                HeroController h = all[i];
                if (h != null && !h.IsDead && h.PoisonMsLeft > 0f && WantedSkillArea.Hits(skill, shape, h.Position.x, h.Position.y))
                    h.HoldWantedPoison(WantedVenomDrain.HoldPoisonMs(skill));
            }
        }

        /// <summary>Venom Drain may start only while a living poisoned hero stands inside its circle round the boss.</summary>
        bool AnyPoisonedInside(WantedSkillDef skill, Vector2 origin)
        {
            IReadOnlyList<HeroController> all = homeZone != null ? homeZone.Heroes.All : null;
            if (all == null) return false;
            var shape = new WantedShapeInstance { OriginX = origin.x, OriginY = origin.y };
            for (int i = 0; i < all.Count; i++)
            {
                HeroController h = all[i];
                if (h != null && !h.IsDead && WantedVenomDrain.CanStartOn(skill, h.PoisonMsLeft) && WantedSkillArea.Hits(skill, shape, h.Position.x, h.Position.y)) return true;
            }
            return false;
        }
    }
}
