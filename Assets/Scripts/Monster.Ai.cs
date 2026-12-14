using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>Monster brain (web updateMonsterAi): returns the velocity for this step and whether the strike lands now.</summary>
    public partial class Monster
    {
        /// <summary>13/12/2026 (user: "quái đi 1 lần tìm người, ko có thì đứng lại idle xíu rồi đi tiếp"): one real search walk (1.8-3.2 s, was 0.5-1.4 s
        /// twitches), then a clear idle rest (1.5-3 s, was 0.6-1.8 s) where the idle animation and blink show, then walk again. Aggro still interrupts both.</summary>
        const float WanderMinMs = 1800f, WanderRandMs = 1400f, IdleMinMs = 1500f, IdleRandMs = 1500f;
        const float WanderSpeedFactor = 0.5f, ChaseSpeedFactor = 0.5f; // web: wander / chase at half speed, return at full speed
        /// <summary>Dormancy: a monster only thinks while a living hero is this close (a bit over the camera diagonal), so empty map parts cost nothing.</summary>
        public const float ActiveRadius = 320f;

        /// <summary>
        /// Picks who to fight. The current target is sticky while it lives, is still within ActiveRadius and the monster is mid-fight (chase /
        /// windup / cooldown); a monster that gave up (idle, wander, return) takes the nearest living hero in range. Null = dormant.
        /// </summary>
        HeroController AcquireTarget()
        {
            Vector2 here = new Vector2(x, y);
            // A wanted skill (Telegraph / Execute) keeps its target too: re-picking the nearest of 40 jittering heroes every tick flipped the boss.
            bool fighting = state == State.Chase || state == State.Windup || state == State.Cooldown
                || (!BossFacingLog.Legacy && (state == State.Telegraph || state == State.Execute));
            if (target != null && fighting && !target.IsDead && target.HomeZone == homeZone && (target.Position - here).sqrMagnitude <= ActiveRadius * ActiveRadius)
            {
                // A wanted boss chasing someone out of reach while another hero stands in reach fights the one in reach instead of walking off
                // (walking after a far ranged hero can pull the stationary boss past its leash: Return turns it home, Chase turns it back).
                if (def.UsesSkills && !BossFacingLog.Legacy && state == State.Chase && (target.Position - here).sqrMagnitude > def.AttackRange * def.AttackRange)
                {
                    HeroController near = Zone.Main != null ? Zone.Main.Heroes.NearestAlive(here, def.AttackRange) : null;
                    if (near != null && near != target) { target = near; if (BossFacingLog.On) facingLog.Retargets++; }
                }
                return target; // a hero who took a portal is not on this map any more
            }
            Zone zone = Zone.Main;
            HeroController picked = zone != null ? zone.Heroes.NearestAlive(here, ActiveRadius) : null;
            if (BossFacingLog.On && def.IsWanted && picked != target) facingLog.Retargets++;
            target = picked;
            return target;
        }

        /// <summary>Aggro range now: a passive (Taurus C01) monster has none until a hero hits it.</summary>
        float AggroRange { get { return Passive && !provoked ? 0f : def.AggroRange; } }

        Vector2 Think(float dtMs, HeroController hero, out bool strike)
        {
            strike = false;
            if (DevStartConfig.FreezeMonsters()) { state = State.Idle; facing = 0; return Vector2.zero; } // TEST flag: stand idle facing down (idle-down art review)
            if (def.UsesSkills) // event bosses and skill bosses (MonsterDef.SkillBoss)
            {
                TickWantedSkills(dtMs);
                facingHoldMs = Mathf.Max(0f, facingHoldMs - dtMs);
                if (BossFacingLog.On) TickFacingLog(dtMs);
            }
            Vector2 here = new Vector2(x, y);
            Vector2 toHero = hero.Position - here;
            float dist = toHero.magnitude;
            Vector2 toHome = home - here;
            float homeDist = toHome.magnitude;
            timer -= dtMs;
            Vector2 dir = Vector2.zero;
            float factor = 1f;

            switch (state)
            {
                case State.Idle:
                    if (dist < AggroRange) { Enter(State.Chase, 0f); break; }
                    if (def.Stationary || timer > 0f) break;
                    float angle = Random.value * Mathf.PI * 2f;
                    wanderDir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    if (homeDist > 0.001f && MonsterLeashRules.WanderTowardHome(homeDist, def.LeashRange)) wanderDir = toHome / homeDist; // never drift past the leash (Rpg/MonsterLeashRules.cs)
                    Enter(State.Wander, WanderMinMs + Random.value * WanderRandMs);
                    break;
                case State.Wander:
                    if (dist < AggroRange) { Enter(State.Chase, 0f); break; }
                    if (timer <= 0f) { Enter(State.Idle, IdleMinMs + Random.value * IdleRandMs); break; }
                    // commit to the homeward heading once past the wander limit (it used to flip home <-> wanderDir every frame at that boundary)
                    if (homeDist > 0.001f && MonsterLeashRules.WanderTowardHome(homeDist, def.LeashRange)) wanderDir = toHome / homeDist;
                    dir = wanderDir; factor = WanderSpeedFactor;
                    break;
                case State.Chase:
                    if (homeDist > def.LeashRange) { Enter(State.Return, 0f); break; }
                    if (def.UsesSkills && TryBeginWantedSkill()) break; // telegraph started: stands still until it lands
                    if (def.Ranged != null ? CanShoot(hero) : dist <= def.AttackRange || TouchesHero(hero, BodyCollisionRules.TouchStrikeSlack)) { Enter(State.Windup, def.WindupMs); break; } // ranged (Monster.Ranged.cs): stops at its range with a clear line
                    if (dist > 0.001f) dir = ApproachDir(toHero, dist);
                    factor = ChaseSpeedFactor;
                    break;
                case State.Windup:
                    FaceTowards(toHero); // telegraph: stand still facing the hero, strike when the timer runs out
                    if (timer <= 0f) { strike = true; Enter(State.Cooldown, def.CooldownMs); }
                    break;
                case State.Cooldown:
                    if (timer <= 0f) Enter(State.Chase, 0f);
                    break;
                case State.Return:
                    if (homeDist < 6f) { provoked = false; if (def.ResetOnReturn) { hp = def.Hp; wantedClock.Reset(); } Enter(State.Idle, 800f); break; } // Taurus: back home = full HP (nobody farms by kiting to the leash edge)
                    // 13/12/2026 (user: "thỉnh thoảng 1 con quái quay mặt liên tục các hướng"): past the leash, Chase sent it to Return and Return
                    // re-aggroed at once, flipping Chase <-> Return every frame (facing hero / home alternately). Re-aggro only once back inside the leash.
                    if (homeDist <= def.LeashRange * 0.9f && MonsterLeashRules.ReaggroOnReturn(def.ResetOnReturn, dist, AggroRange)) { Enter(State.Chase, 0f); break; } // Taurus: no turning back (it froze at the leash edge, hits dropped)
                    dir = toHome / homeDist;
                    break;
                // Wanted Boss skill (NORMAL/Chase above -> Telegraph -> Execute -> back to Chase; Monster.WantedSkills.cs): the boss stands still
                // through both (dir stays zero) -- the shape and its strike instant were locked when the telegraph began.
                case State.Telegraph:
                    if (timer <= 0f)
                    {
                        if (pendingSkill != null && pendingSkill.ChargeMs > 0) BeginCharge(); // a charge dashes first, hitting as it reaches each hero (Monster.WantedCharge.cs)
                        else { FireWantedSkill(); Enter(State.Execute, ExecuteMs); }
                    }
                    break;
                case State.Execute:
                    if (Charging) return ChargeStep(dtMs);
                    if (timer <= 0f) Enter(State.Chase, 0f);
                    break;
            }
            if (dir == Vector2.zero) return Vector2.zero;
            FaceTowards(dir, false, 0f); // dir is a unit vector: the 4-unit "tiny offset" guard is for raw hero offsets and would freeze the facing while moving
            return dir * (def.Speed * factor * SpeedScale * MapUnitScale.Current); // same scale as the hero's walk on 1.5x-drawn maps (HeroController)
        }

        void Enter(State next, float ms)
        {
            if (next == State.Return && state != State.Return && BossFacingLog.On && def.IsWanted) facingLog.Returns++;
            state = next; timer = ms;
        }

        float facingHoldMs; // wanted bosses: time left before the facing may turn again (MonsterFacingRule.WantedHoldMs)

        /// <summary>Turns toward `d` with hysteresis (Rpg/MonsterFacingRule.cs): tiny vectors and near-diagonal jitter keep the current facing, and
        /// a wanted boss holds a new facing for a moment. `force` (a cone skill locking its aim) turns at once by plain axis dominance.</summary>
        /// `minLen`: below this length the vector is ignored (default: a hero standing on the monster's feet); pass 0 for unit move directions.
        void FaceTowards(Vector2 d, bool force = false, float minLen = MonsterFacingRule.MinVectorUnits)
        {
            if (d == Vector2.zero) return;
            int next;
            if (BossFacingLog.Legacy || force) next = MonsterFacingRule.Plain(d.x, d.y);
            else if (def.UsesSkills && facingHoldMs > 0f) return;
            else next = MonsterFacingRule.Sticky(facing, d.x, d.y, minLen);
            if (next == facing) return;
            facing = next;
            if (!def.UsesSkills) return;
            facingHoldMs = MonsterFacingRule.WantedHoldMs;
            if (BossFacingLog.On) facingLog.Turns++;
        }

        /// <summary>Sweet Citadel map 1 (14/12/2026, ChatGPT in-game review P0-04: "the hero vanished in the crowd"): monsters keep ~0.55 H (20 units) between
        /// their feet and approach from spread spots round the hero. Every other map keeps the old spacing (0 = no extra).</summary>
        static float CrowdSpacing { get { return SweetCitadel1Map.Is(MapRegistry.Current) ? 20f : 0f; } }

        /// <summary>Chase heading. Sweet Citadel: while farther than 1.2 x its reach, a monster heads for its own spot on a ring round the hero (golden-angle
        /// slot from its net id, radius 0.8 x its reach) instead of the hero's feet, so a pack fans out round the hero; close in, straight at the hero.</summary>
        Vector2 ApproachDir(Vector2 toHero, float dist)
        {
            if (CrowdSpacing <= 0f || dist <= def.AttackRange * 1.2f) return toHero / dist;
            float a = NetId * 2.39996f;
            Vector2 aim = toHero + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (def.AttackRange * 0.8f);
            float m = aim.magnitude;
            return m > 0.001f ? aim / m : toHero / dist;
        }

        /// <summary>Gentle push so monsters do not stack on one pixel. The radius grows with the hit boxes of the pair (05/12/2026, Clockwork Outskirts V2: the big Ironfang Hounds
        /// piled into one blob round the hero; ChatGPT review: ~25-35 % more spacing): 0.3 x (hitW + hitW), never under the old 10 units, so small monsters keep the old feel.</summary>
        Vector2 Separation()
        {
            float spacing = CrowdSpacing;
            Vector2 push = Vector2.zero;
            IReadOnlyList<Monster> all = All;
            for (int i = 0; i < all.Count; i++)
            {
                Monster o = all[i];
                if (o == this || o.IsDying) continue;
                Vector2 d = new Vector2(x - o.x, y - o.y);
                float m = d.magnitude;
                float r = Mathf.Max(Mathf.Max(10f, 0.3f * (def.HitW + o.def.HitW)), spacing);
                if (m < r && m > 0.001f) push += d / m * 30f;
            }
            return push;
        }
    }
}
