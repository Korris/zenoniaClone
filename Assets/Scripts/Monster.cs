using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Frost Hollow monster, AI ported from the web monster-ai-system: idle -> wander -> chase (aggro range) -> windup (telegraph) ->
    /// attack -> cooldown -> chase | return (leash). Walks on the tile collision grid, takes knockback + white flash, fades out on
    /// death and tells the spawner so the zone can schedule a respawn. See Monster.Ai.cs (brain) and Monster.Visuals.cs (sprites).
    /// </summary>
    public partial class Monster : MonoBehaviour
    {
        // Telegraph / Execute are appended (not inserted) so NetStateCode / ProxyApply stay wire-compatible with existing saves and older clients.
        enum State { Idle, Wander, Chase, Windup, Cooldown, Return, Dying, Telegraph, Execute }

        const float WalkFrameMs = 160f, HitFlashMs = 100f, KnockbackMs = 120f;
        const float RecoveryMs = 240f;            // attack follow-through frames after the strike (web HD_MONSTER_ATTACK)
        const float FadeMs = 700f;
        static readonly List<Monster> NoMonsters = new List<Monster>();

        // The monster list, kill counter and boss live in the Zone; these getters keep the old call sites working.
        public static IReadOnlyList<Monster> All { get { return Zone.Main != null ? Zone.Main.Monsters : NoMonsters; } }
        public static int Kills { get { return Zone.Main != null ? Zone.Main.Kills : 0; } }
        /// <summary>The current map's living boss (HUD boss bar), or null.</summary>
        public static Monster Boss { get { return Zone.Main != null ? Zone.Main.Boss : null; } }
        /// <summary>The living daily Wanted Boss of this map (online only), or null.</summary>
        public static Monster Wanted { get { return Zone.Main != null ? Zone.Main.Wanted : null; } }
        public static void ResetStatics() { Zone.ResetMain(); }

        MonsterDef def;
        Vector2 home, wanderDir, knock;
        int zone;                                  // spawn zone index, -1 = boss (never respawns)
        /// <summary>Only fights back (Taurus C01, set by MonsterSpawner from Zone.Passive): ignores heroes until it is hit, calms down again at home. See Monster.Ai.cs.</summary>
        public bool Passive;
        bool provoked;                             // a passive monster that was hit: acts like a normal one until it is back home
        float x, y, hp, timer, animTimer, flash, knockLeft, knockTotal, deathTimer;
        Vector2 pullTarget;
        float pullLeft;
        int facing;                                // 0 down, 1 up, 2 left, 3 right
        State state = State.Idle;
        Sprite[][] walk, attack, idle; // idle: optional "<sheet>-idle.png" (walk layout), the standing loop; null = the walk sheet's frame 0
        Sprite[][] idleBlink; // optional "<sheet>-idle-blink.png" (idle layout, eyes closed): swapped in for one idle frame every few loops (Monster.Visuals)
        Color artTint = Color.white;               // only tinted while drawing a fallback sheet (Monster.Visuals.cs)
        SpriteRenderer body, shadow, barBack, barFill;
        bool headless;                             // dedicated server: simulation only, no sprites / renderers
        HeroController target;                     // sticky aggro target (Monster.Ai.cs)
        bool proxy;                                // client view of a server monster (Monster.Net.cs)
        Zone homeZone;                             // the zone this monster lives in (a server runs several)
        /// <summary>Per-zone entity id (server assigned on a client).</summary>
        public ushort NetId;

        public float Def { get { return def.Def; } }
        /// <summary>Web monster type id (frostSlime, iceGoblin ...), the key of the RPG loot table.</summary>
        public string Type { get { return def.Sheet; } }
        public Vector2 Feet { get { return new Vector2(x, y); } }
        public string DisplayName { get { return def.Name; } }
        public float MaxHp { get { return def.Hp; } }
        public float Hp { get { return hp; } }
        /// <summary>A capture ball is being resolved on it (PetCaptureService): nobody else throws meanwhile.</summary>
        [System.NonSerialized] public bool CaptureLocked;
        /// <summary>It was caught as a pet: it goes away with no loot, EXP or kill credit (KillRewards skips it); the spawner still replaces it.</summary>
        public bool WasCaptured { get; private set; }
        public bool IsDying { get { return state == State.Dying; } }
        public Rect Box { get { return new Rect(x - def.HitW * 0.5f, y, def.HitW, def.HitH); } }
        /// <summary>Body a melee lock slash has to touch (Warrior, LockTargetRules.BodyHalfWidth): the hit box, widened to the painted body for monsters drawn
        /// larger than it (bosses), feet-anchored, at least as tall as it is half wide.</summary>
        public Rect MeleeBody
        {
            get
            {
                float hw = Rpg.LockTargetRules.BodyHalfWidth(def.HitW, def.BodyHeightUnits * DrawScale);
                return new Rect(x - hw, y, hw * 2f, Mathf.Max(def.HitH, hw));
            }
        }
        /// <summary>Body centre used for AoE distance (web: feet - 6).</summary>
        public Vector2 Center { get { return new Vector2(x, y + 6f); } }

        public static Monster Create(Transform parent, MonsterDef definition, Vector2 feet, int zoneIndex) { return Build(parent, definition, feet, zoneIndex, false, 0); }

        /// <summary>Client side view of a server monster (no AI: Monster.Net.cs drives it from snapshots / events).</summary>
        public static Monster CreateProxy(Transform parent, MonsterDef definition, Vector2 feet, ushort netId) { return Build(parent, definition, feet, -2, true, netId); }

        static Monster Build(Transform parent, MonsterDef definition, Vector2 feet, int zoneIndex, bool asProxy, ushort netId)
        {
            var go = new GameObject("Monster_" + definition.Sheet);
            go.transform.SetParent(parent, false);
            var m = go.AddComponent<Monster>();
            m.proxy = asProxy;
            m.Init(definition, feet, zoneIndex);
            Zone zone = Zone.Main;
            m.homeZone = zone;
            if (zone != null)
            {
                zone.Monsters.Add(m);
                if (asProxy) { m.NetId = netId; zone.Ids.Register(netId, m); }
                else m.NetId = zone.Ids.Alloc(m);
                if (definition.IsWanted) zone.Wanted = m; else if (definition.IsBoss) zone.Boss = m; // the event boss never takes the map boss's slot
            }
            if (!asProxy && definition.IsBoss) NetEventBus.BossSpawned(m);
            return m;
        }

        void Init(MonsterDef definition, Vector2 feet, int zoneIndex)
        {
            def = definition;
            home = feet; x = feet.x; y = feet.y; zone = zoneIndex;
            hp = def.Hp;
            timer = 600f;
            animTimer = Random.value * 1000f;
            headless = NetMode.NoViews;
            swing = MonsterSwingStyle.For(def); // weapon swing pacing (also the server's snapshot frame) + trail: Monster.Swing.cs
            transform.position = new Vector3(x, y, 0f);
            if (headless) return; // server: no sprite sheets, shadow, body or HP bar
            LoadSheets();
            shadow = ProceduralSprites.Child(transform, "Shadow", ProceduralSprites.Shadow());
            bool big = def.IsBoss || def.IsWanted;
            float sw = big && FakeSun.Enabled ? FootRadius * 2.1f : def.HitW + 2f; // FakeSun: a boss blob follows its foot core, not the painted width (spec 2.4)
            shadow.transform.localScale = new Vector3(sw, sw, 1f);
            body = ProceduralSprites.Child(transform, "Body", null);
            GroundShadowBlobs.Attach(shadow, big ? ShadowKind.Boss : ShadowKind.Monster, body.transform, 0.3f, body); // body y = Earth Break lift; body height sizes the map-profile shadow
            body.sharedMaterial = FeelMaterials.SpriteFlash; // white-flash capable sprite shader
            body.transform.localScale = new Vector3(DrawScale, DrawScale, 1f);
            barBack = ProceduralSprites.Child(transform, "BarBack", ProceduralSprites.White(true));
            barFill = ProceduralSprites.Child(transform, "BarFill", ProceduralSprites.White(true));
            barBack.color = new Color(0f, 0f, 0f, 0.7f);
            barFill.color = new Color(0.9f, 0.2f, 0.25f, 1f);
            transform.position = new Vector3(x, y, 0f);
            Render();
        }

        void OnDestroy()
        {
            Zone zone = homeZone;
            if (zone == null) return;
            zone.Monsters.Remove(this);
            zone.Ids.Release(NetId, zone.TimeMs);
            if (zone.Boss == this) zone.Boss = null;
            if (zone.Wanted == this) zone.Wanted = null;
        }

        /// <summary>The zone slept for `ms`: a corpse finished fading meanwhile. The living stay as they were (they would have been dormant without a hero anyway).</summary>
        public void FastForwardDeath(float ms) { if (state == State.Dying) deathTimer += ms; }

        void Update()
        {
            Zone.Enter(homeZone);
            // A script recompile during Play mode wipes runtime-built references (body, HP bar):
            // drop the stale monster instead of throwing a NullReferenceException every frame.
            if (!headless && (body == null || barBack == null || barFill == null)) { Destroy(gameObject); return; }
            float dt = GameClock.Dt, dtMs = dt * 1000f;
            animTimer += dtMs;
            flash = Mathf.Max(0f, flash - dtMs);
            if (proxy) { ProxyUpdate(dtMs); return; }
            if (state == State.Dying)
            {
                deathTimer += dtMs;
                if (deathTimer >= FadeMs) { Destroy(gameObject); return; }
            }
            else Step(dt, dtMs);
            transform.position = new Vector3(x, y, 0f);
            Render();
        }

        /// <summary>
        /// One simulation step: knockback slide, or the AI intent. The AI only runs while a living hero is within ActiveRadius (dormancy: far
        /// monsters freeze in place and resume on wake, which also matches the old "frozen while the hero is dead").
        /// </summary>
        void Step(float dt, float dtMs)
        {
            float dx = 0f, dy = 0f;
            if (TickStatus(dtMs)) return;
            if (practiceOpponent != null)
            {
                // sparring bot: a hero's hit does not knock the player back, so the bot's body ignores knockback / pull too; the Mechanic's
                // combo finisher knocked it every 1.1 s and froze its attack timers (26/12/2026 user: bot Warrior loses a basic-attack duel)
                knockLeft = 0f; pullLeft = 0f;
                PracticeMove(dt);
                return;
            }
            bool pulling = pullLeft > 0f;
            if (pullLeft > 0f)
            {
                Vector2 step = (pullTarget - Center) * Mathf.Min(1f, dtMs / pullLeft);
                dx = step.x; dy = step.y;
                pullLeft = Mathf.Max(0f, pullLeft - dtMs);
            }
            else if (knockLeft > 0f)
            {
                // Fx on: ease-out slide (fast start, soft stop) with the same average speed; off: constant velocity.
                float k = FeelConfig.FxOn ? 2f * knockLeft / knockTotal : 1f;
                dx = knock.x * k * dt; dy = knock.y * k * dt; knockLeft -= dtMs;
            }
            else
            {
                if (practiceOpponent != null)
                {
                    PracticeMove(dt);
                    return;
                }
                HeroController hero = AcquireTarget();
                if (hero == null) return;
                RefreshCrowd(); // this frame's attack slots (Monster.Crowd.cs), read by Think
                bool strike;
                Vector2 move = Think(dtMs, hero, out strike);
                dx = move.x * dt; dy = move.y * dt;
                if (strike) Strike(hero);
            }
            // Crowd separation (Monster.Crowd.cs): also while standing (winding up, cooling down, waiting on a slot), so a pack never stays stacked.
            if (!pulling && !Charging && (state == State.Chase || state == State.Windup || state == State.Cooldown)) { RefreshCrowd(); Vector2 sep = Separation(); dx += sep.x * dt; dy += sep.y * dt; }
            if (dx == 0f && dy == 0f) return;
            if (!Charging) ClipAgainstHeroes(ref dx, ref dy); // soft collision: stops at a hero's feet, never shoves (Monster.BodyCollision.cs); a charge runs through
            if (dx == 0f && dy == 0f) return;
            bool bx, by;
            Vector2 p = FrostHollowMap.Move(new Vector2(x, y), dx, dy, def.HitW, def.HitH, out bx, out by);
            x = p.x; y = p.y;
            if ((bx || by) && state == State.Wander) timer = 0f; // wandering into a wall picks a new direction
        }

        void Strike(HeroController hero)
        {
            if (def.Ranged != null) { FireRangedShot(hero); return; } // the projectile does the hitting (MonsterProjectile)
            float distance = Vector2.Distance(hero.Position, new Vector2(x, y));
            bool landed = UsesSpacing ? distance <= StandOff + Rpg.MonsterCrowdRules.StrikeSlack
                : distance <= def.AttackRange + 10f || TouchesHero(hero, 10f);
            if (landed) hero.TakeDamage(CombatMath.Damage(def.Atk, 1f, hero.DefStat));
            SwingStruck(hero, landed); // impact picture on the damage frame (Monster.Swing.cs)
            if (def.IsBoss) CameraFollow.AddTrauma(0.25f); // was 0.5: with the hurt shake on top it pinned the camera (2026-11-17)
        }

        /// <summary>Caught as a pet (PetCaptureService): vanishes like a death, but KillRewards pays nothing for it.</summary>
        public void Captured(HeroController by)
        {
            if (IsDying || proxy) return;
            WasCaptured = true;
            hp = 0f; state = State.Dying; deathTimer = 0f; target = null;
            NetEventBus.MonsterHit(this, by, 0, Vector2.zero, false, false, true);
            if (homeZone != null) homeZone.OnMonsterDied(this, zone);
        }

        /// <summary>Short, collision-respecting gather. Uses simulation movement; clients follow snapshots, bosses stay put.</summary>
        public void PullToward(Vector2 focus, float maxUnits, float durationMs = 120f)
        {
            if (!NetMode.IsAuthority || proxy || IsDying || def.IsBoss || maxUnits <= 0f) return;
            Vector2 offset = Vector2.ClampMagnitude(focus - Center, maxUnits);
            if (offset.sqrMagnitude < 0.0001f) return;
            pullTarget = Center + offset;
            pullLeft = Mathf.Max(1f, durationMs);
            knockLeft = 0f;
        }

        /// <summary>
        /// Applies a hit. `src` is the attacking hero (kill credit, damage table, aggro); null credits the local player so single-player
        /// call sites without an attacker keep working.
        /// </summary>
        public void TakeHit(int dmg, Vector2 knockVel, bool crit, bool finisher, bool quietFx = false, HeroController src = null)
        {
            if (IsDying || proxy) return;
            if (practiceOpponent != null && src == practiceOpponent) return;
            if (state == State.Return && def.ResetOnReturn) return; // walking home to reset: no damage in between (BIBLE XII leash rule)
            if (src == null) src = LocalPlayer.Hero;
            if (src != null && !dotTick) src.PetAttackLanded(this); // the owner's pet marks this monster (HeroController.Pet.cs)
            dmg = SkillHitHooks.Modify(src, this, dmg, quietFx); // mark multiplier, Death Mark charges, next-hit buffs
            if (def.IsBoss && src != null && src.Rpg != null && src.Rpg.PetBonus.BossDamage > 0) dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * (float)(1 + src.Rpg.PetBonus.BossDamage))); // Frozen Dominion bond
            Credit(src, Mathf.Min(dmg, Mathf.Max(1, Mathf.CeilToInt(hp)))); // overkill does not count towards the damage share
            if (src != null && !src.IsDead) target = src; // whoever hurts it becomes the sticky target
            hp -= dmg;
            bool fx = FeelConfig.FxOn;
            if (knockVel != Vector2.zero && !def.IsBoss) // the boss is too heavy to be shoved around
            {
                pullLeft = 0f;
                knock = fx ? knockVel * FeelConfig.KnockbackMultiplier : knockVel;
                knockTotal = knockLeft = fx ? FeelConfig.KnockbackMs : KnockbackMs;
                // 2026-11-15 (docs/reference/combo-knockback-chatgpt.md): a push (combo finisher or a skill) cancels the strike being wound up; the
                // recovery only counts down once the slide ends (Think does not run while sliding). Hits that do not push leave the windup alone.
                if (state == State.Windup) { Enter(State.Cooldown, Rpg.StatusRules.KnockInterruptRecoverMs); CancelSwingFx(); }
            }
            provoked = true;
            if (state == State.Idle || state == State.Wander || state == State.Return) { state = State.Chase; timer = 0f; }
            HitFx(dmg, knockVel, crit, finisher, quietFx, !NetMode.IsOffline && src != LocalPlayer.Hero);
            NetEventBus.MonsterHit(this, src, dmg, knockVel, crit, finisher, quietFx);
            if (hp > 0f) return;
            hp = 0f;
            state = State.Dying;
            deathTimer = 0f;
            target = null;
            if (practiceOpponent == null && homeZone != null) homeZone.OnMonsterDied(this, zone);
        }
    }
}
