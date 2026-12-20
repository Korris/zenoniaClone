using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Playable hero (warrior / wizard / mechanic): movement on the Frost Hollow collision grid (8-dir input, 4-dir facing),
    /// class combo (melee swing or ranged bolts), dash, hurt / death / respawn at the entrance.
    /// HP / MP and the combat stats live in the RPG PlayerState (level + equipment); RpgSession owns it and saves it.
    /// Everything advances with GameClock.Dt in Update (vsync-paced, camera follows in LateUpdate).
    /// World units == web world pixels; y points up (web y points down).
    /// </summary>
    public partial class HeroController : MonoBehaviour
    {
        /// <summary>The hero this process plays (offline hero, host / client own hero), or null on a dedicated server. Lives in LocalPlayer.</summary>
        public static HeroController Instance { get { return LocalPlayer.Hero; } }
        /// <summary>Scripted input: debug party members and network-driven heroes. Null = the keyboard / touch controls.</summary>
        public System.Func<GameKey, bool> AiHeld, AiPressed;
        /// <summary>Online (predicted local hero and the server's hero of a remote player): the frame being simulated asks to ride. Null = offline rules (the C key, HeroController.Mount.cs).</summary>
        public System.Func<bool> AiMounted;
        bool Held(GameKey k) { return AiHeld != null ? AiHeld(k) : InputAdapter.Held(k); }
        bool Pressed(GameKey k) { return AiPressed != null ? AiPressed(k) : InputAdapter.Pressed(k); }
        /// <summary>Screenshot tooling only (--god): this hero ignores all incoming damage.</summary>
        public bool God;
        /// <summary>Per-zone entity id (assigned when the hero joins a Zone; 0 = not in a zone).</summary>
        public ushort NetId;
        /// <summary>The zone this hero stands in (a server runs several; a portal changes it).</summary>
        public Zone HomeZone { get; private set; }
        /// <summary>RPG progress owner (EXP, pickups, potions, death penalty); null for debug party members.</summary>
        public PlayerRpg Owner;

        const float DashMs = 165f, DashSpeed = 220f, DashCooldownMs = 400f;
        const float HurtMs = 220f, InvulnMs = 500f, RespawnMs = 1400f, ZoneArrivalInvulnMs = 2000f;
        const float HpRegenPerSecond = 0.6f;
        const float CritChance = 0.08f;
        const float BoxW = 10f, BoxH = 8f;       // web HERO_HITBOX, feet-anchored

        // Direction index == sheet row: 0 down, 1 up, 2 left, 3 right.
        static readonly Vector2[] DirVec = { new Vector2(0f, -1f), new Vector2(0f, 1f), new Vector2(-1f, 0f), new Vector2(1f, 0f) };
        static readonly float[] DirAngle = { -90f, 90f, 180f, 0f };

        ComboSystem combo;
        readonly List<ComboEvent> events = new List<ComboEvent>(4);
        HeroRenderer view;                       // null on a headless server: no sprites, Render is a no-op
        HeroClassDef cls;
        const float StabGapMs = 90f;
        float stabLeft;
        ComboHit stabHit;
        int stabStep;
        float x, y;
        PlayerState rpg;
        float hp { get { return rpg.Hp; } set { rpg.Hp = value; } }
        int facing;
        float invuln, hurt, dashLeft, dashCooldown, animTimer, idleTimer, deathTimer;
        /// <summary>Wanted Boss freeze (docs/wanted-boss-skills-design.md): ms left with no move / attack / skill / dash. See HeroController.WantedStatus.cs.</summary>
        float frozenMs;
        Vector2 dashDir;
        bool dead, moving;
        string gearLabel = "";

        public HeroClassDef Class { get { return cls; } }
        public HeroRenderer View { get { return view; } }
        public float Hp { get { return hp; } }
        public float MaxHp { get { return rpg.MaxHp; } }
        public float AtkStat { get { return rpg.DamageAtk * HeroBuffs.AtkMul(this); } } // what hits are rolled from: pet bonus and temporary ATK buffs included
        public float SupportAtkStat { get { return rpg.Atk * HeroBuffs.AtkMul(this); } } // what heals and shields scale from: a damage pet does not raise them
        public float DefStat { get { return rpg.Def * HeroBuffs.DefMul(this); } }
        public float CritBonus { get { return rpg.CritBonus; } }
        public PlayerState Rpg { get { return rpg; } }
        /// <summary>Durability of the worn pet, 0 for none: what SelfState tells the owner, and nobody else.</summary>
        /// <summary>Where the hero is DRAWN: the sim spot, or for the online local hero the smoothed (interpolated + error blended) one.</summary>
        public Vector2 Position { get { return predicted ? predictor.VisualPos : new Vector2(x, y); } }
        /// <summary>Feet-anchored body box (web HERO_HITBOX) at Position: what a monster projectile has to touch.</summary>
        public Rect Box { get { Vector2 p = Position; return new Rect(p.x - BoxW * 0.5f, p.y, BoxW, BoxH); } }
        public int Facing { get { return facing; } }
        public bool IsDead { get { return dead; } }
        public bool IsBasicAttacking { get { return combo != null && combo.IsAttacking; } }
        /// <summary>Current basic attack phase for dev-only presentation layers such as the Astral Kin test figure.</summary>
        public ComboPhase BasicAttackPhase { get { return combo != null ? combo.Phase : ComboPhase.Idle; } }
        /// <summary>0..1 progress through the current basic attack, for dev-only presentation layers.</summary>
        public float BasicAttackProgress { get { return combo != null ? combo.PhaseProgress : 0f; } }
        public string GearLabel { get { return gearLabel; } }

        /// <summary>party = an extra AI-driven hero: it never becomes the LocalPlayer (the HUD, camera and touch controls keep following the player).</summary>
        public void Init(HeroRenderer renderer, PlayerState state, bool party = false)
        {
            if (!party) LocalPlayer.Set(this);
            view = renderer;
            Setup(renderer.Class, state);
            SetupLook(!party); // saved look on the renderer; --layered-test draws party members layered (HeroController.Look.cs)
            RefreshGearLabel();
            Render();
        }

        /// <summary>Dedicated-server hero: same simulation, no HeroRenderer, no sprites; Render and the gear label are skipped.</summary>
        public void InitHeadless(HeroClassDef def, PlayerState state)
        {
            view = null;
            Setup(def, state);
        }

        void Setup(HeroClassDef def, PlayerState state, ushort serverId = 0)
        {
            cls = def;
            rpg = state ?? PlayerState.NewGame(RpgSession.ClassId(cls.Id));
            combo = new ComboSystem(cls.Hits, cls.ChainMs, cls.InputBufferMs);
            ResetSkillState();
            if (view != null) SkillExecutor.Preload(rpg.ClassId); // first-cast hitch fix: load the painted skill art now
            x = GameConfig.HeroStart.x;
            y = GameConfig.HeroStart.y;
            transform.position = new Vector3(x, y, 0f);
            HomeZone = Zone.Main;
            if (HomeZone != null) HomeZone.Heroes.Add(this, serverId);
        }

        /// <summary>
        /// A portal put this hero on another map: nothing of the old map's action carries over (dash, swing, cast lock; cooldowns, buffs and HP stay). Same on the server and on the
        /// predicting client, so both start the new zone in one state. The hero cannot react until the client has faded in, so it is invulnerable for that long.
        /// </summary>
        public void ArriveInZone(Vector2 feet, int dir)
        {
            dashLeft = 0f; hurt = 0f; stabLeft = 0f; castLeft = 0f; afterCastLeft = 0f; castSkill = 0; moving = false; animTimer = 0f;
            Dismount(false); // a portal ends the ride
            ClearWantedFreeze();
            combo.Reset();
            invuln = Mathf.Max(invuln, ZoneArrivalInvulnMs);
            Teleport(feet, dir);
        }

        /// <summary>Server: moves this hero's zone membership (the caller already left the old zone); a client re-binds its id the same way.</summary>
        public void JoinZone(Zone zone, ushort serverId = 0)
        {
            HomeZone = zone;
            zone.Heroes.Add(this, serverId);
        }

        /// <summary>Takes this hero out of play right away (class switch): leaves the zone and drops its RPG owner so nothing can still target or pay it.</summary>
        public void Retire()
        {
            Owner = null;
            LocalPlayer.Clear(this);
            if (HomeZone != null) HomeZone.Heroes.Remove(this);
        }

        void OnDestroy()
        {
            LocalPlayer.Clear(this);
            if (HomeZone != null) HomeZone.Heroes.Remove(this);
        }

        /// <summary>Debug / screenshot helper: put the hero on a tile (feet) and face a direction.</summary>
        public void Teleport(Vector2 feet, int dir) { glide = Vector2.zero; x = feet.x; y = feet.y; facing = dir; if (predicted) predictor.OnTeleport(); transform.position = new Vector3(x, y, 0f); }
        Vector2 glide;

        void Update()
        {
            Zone.Enter(HomeZone);
            float dt = GameClock.Dt;
            float dtMs = dt * 1000f;
            SyncHairStyleOnline(); // local hero online: the chosen head goes to the server when it changes (also for bot-driven test clients)
            if (proxy) { ProxyTick(dtMs); return; }
            if (GameClock.Paused) { Render(); return; } // inventory open: frozen, no input
            HandleGearKeys();
            if (predicted) predictor.Tick(dt);          // online local hero: fixed 1/30 s steps, drawn smoothed
            else if (StepGate != null) GatedSteps(dt);  // server-side hero of a remote player: one input frame per fixed step
            else StepOnce(dt);
            TickPet(dtMs); // Pet Companion skills (authority only, HeroController.Pet.cs)
            TickMount(dtMs); // mount keys + ride-breaking events (HeroController.Mount.cs)
            Vector2 at = Position;
            transform.position = new Vector3(at.x, at.y, 0f);
            Render();
        }

        /// <summary>One sim step of `dt` seconds: death timer + respawn, or the living hero's rules.</summary>
        void StepOnce(float dt)
        {
            float dtMs = dt * 1000f;
            if (dead) StepDead(dtMs); // a player's hero stays down until Return to town / an ally revives it (HeroController.Death.cs)
            else
            {
                Simulate(dt, dtMs);
            }
        }

        void Simulate(float dt, float dtMs)
        {
            if (AiMounted != null) StepMount(AiMounted()); // ride / get off exactly at the input frame, on the client and on the server
            invuln = Mathf.Max(0f, invuln - dtMs);
            hurt = Mathf.Max(0f, hurt - dtMs);
            dashCooldown = Mathf.Max(0f, dashCooldown - dtMs);
            debuffImmunity.Tick(dtMs); // Purification's immunity (HeroController.Death.cs)
            frozenMs = Mathf.Max(0f, frozenMs - dtMs); // ticks the same on the predicted copy (dash / invuln / hurt already do): RestoreSim / PredictFreeze set it, this just counts it down
            if (!predicted) TickWantedStatus(dtMs); // a predicting client shows the server's slow / poison the same way it shows its HP
            if (!predicted) hp = Mathf.Min(MaxHp, hp + HpRegenPerSecond * dt); // a predicting client shows the server's HP
            if (frozenMs > 0f) { moving = false; return; } // Wanted Boss freeze: no move / attack / skill / dash, frame held still (idleTimer / animTimer untouched)
            idleTimer += dtMs;
            if (TickSkill(dt, dtMs)) return; // rooted by a skill cast

            Vector2 input = ReadMove();
            bool dashing = dashLeft > 0f;
            if (!combo.IsAttacking && !dashing && input != Vector2.zero) UpdateFacing(input);

            if (!dashing) { int skill = PressedSkill(); if (skill >= 0 && TryCastSkill(skill)) return; }
            if (!dashing && Pressed(GameKey.Attack)) combo.PressAttack();
            if (!dashing && !combo.IsAttacking && dashCooldown <= 0f && Pressed(GameKey.Dash))
            {
                dashDir = input != Vector2.zero ? input.normalized : DirVec[facing];
                dashLeft = DashMs;
                dashCooldown = DashCooldownMs;
                animTimer = 0f;
                dashing = true;
            }

            UpdateRangedCastFx();
            events.Clear();
            combo.Update(dtMs * HeroBuffs.AtkSpeedMul(this) * (float)(1 + rpg.PetPassive(PetPassive.AttackSpeed)), events); // Thunder Sprite: +attack speed (the client mirror has the same pet, so prediction agrees)
            for (int i = 0; i < events.Count; i++) if (events[i].Type == ComboEventType.Hit) DoHit(events[i].Step);
            // Turn only after the completed strike lands; never rotate its hit box halfway through a swing.
            if (cls.Id == HeroClass.Warrior && input != Vector2.zero)
                for (int i = 0; i < events.Count; i++)
                    if (events[i].Type == ComboEventType.End) { UpdateFacing(input); break; }
            UpdateLockTarget(); // lock-target slash (Warrior): a new windup locks its monster and turns the hero to it
            if (stabLeft > 0f && (stabLeft -= dtMs) <= 0f) MeleeStrike(stabHit, stabStep, true);

            Vector2 vel = Vector2.zero;
            if (dashing)
            {
                vel = dashDir * DashSpeed;
                dashLeft -= dtMs;
                animTimer += dtMs;
            }
            else if (combo.IsAttacking)
            {
                ComboHit hit = combo.CurrentHit;
                // Lunge forward during windup + active only (web stepPx; 0 for the ranged classes).
                // A knockback can open a gap during the active frame. Finish the
                // planted cut before AttackChase closes that gap on the next step.
                if (hit != null && hit.StepPx > 0f && combo.Phase != ComboPhase.Recover &&
                    !LockedInReach() && !(LocksTarget && AstralKinDemo.UsesLionStance(this)))
                    vel = DirVec[facing] * (hit.StepPx / ((hit.WindupMs + hit.ActiveMs) / 1000f));
            }
            else
            {
                vel = input * rpg.Speed * WantedSpeedFactor * MountSpeedFactor * MapUnitScale.Current; // MapUnitScale (13/12 user: "map bãi biển đi chậm hơn"): units drawn 1.5x there, so the walk keeps the same body-lengths per second; riding: +MountDef.SpeedBonus (HeroController.Mount.cs)
            }
            bool harbor2 = MapRegistry.Current is ChristmasHarbor2Map;
            bool square = MapRegistry.Current is ChristmasHarbor3Map;
            if ((square || harbor2 || MapRegistry.Current is ChristmasHarborMap) && !dashing && !combo.IsAttacking)
            {
                if (square ? ChristmasHarbor3Map.OnIce(x,y) : harbor2 ? ChristmasHarbor2Map.OnIce(x,y) : ChristmasHarborMap.OnIce(x,y))
                {
                    float acceleration = input == Vector2.zero ? 1.65f : 3.5f;
                    glide = Vector2.MoveTowards(glide, vel * 1.15f, rpg.Speed * acceleration * dt);
                    vel = glide;
                }
                else glide = vel;
            }
            else glide = Vector2.zero;
            moving = !combo.IsAttacking && vel != Vector2.zero;
            if (moving && !dashing) animTimer += dtMs;
            else if (!dashing) animTimer = 0f;

            Vector2 step = BodyCollide(vel * dt, dt); // soft collision with monster feet (HeroController.BodyCollision.cs)
            if (step == Vector2.zero) return;
            bool bx, by;
            Vector2 p = FrostHollowMap.Move(new Vector2(x, y), step.x, step.y, BoxW, BoxH, out bx, out by);
            if (bx) glide.x = 0;
            if (by) glide.y = 0;
            x = p.x; y = p.y;
        }

        Vector2 ReadMove()
        {
            float ix = (Held(GameKey.Right) ? 1f : 0f) - (Held(GameKey.Left) ? 1f : 0f);
            float iy = (Held(GameKey.Up) ? 1f : 0f) - (Held(GameKey.Down) ? 1f : 0f);
            var v = new Vector2(ix, iy);
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }

        void UpdateFacing(Vector2 m)
        {
            bool h = m.x != 0f, v = m.y != 0f;
            int hf = m.x > 0f ? 3 : 2, vf = m.y > 0f ? 1 : 0;
            if (h && !v) facing = hf;
            else if (v && !h) facing = vf;
            else if (h && v && facing != hf && facing != vf) facing = hf; // diagonal: keep facing if it matches a pressed axis
        }

        void Respawn()
        {
            dead = false;
            ResetSkillState();
            x = GameConfig.HeroStart.x;
            y = GameConfig.HeroStart.y;
            facing = 0;
            invuln = 1500f;
            hurt = 0f;
            dashLeft = 0f;
            combo.Reset();
            // -10% of the current-level EXP, full HP / MP. Last, so the revive event (toast + save) sees the respawn position.
            debuffImmunity.Clear();
            if (Owner != null) Owner.Revive(); else rpg.Revive();
            NetEventBus.HeroRespawned(this, null);
        }

        void HandleGearKeys()
        {
            if (view == null || AiPressed != null || dead) return; // headless / scripted heroes ignore the debug look keys; R is "Return to town" while dead
            bool changed = false;
            int tier = view.Tier;
            bool enh = view.Enhanced;
            int shieldStep = HeroHeadLayer.ShieldKeyStep(); // Shift+X / Shift+Z: shield art of a baked skin (own key; X / Z = sword tier on the desktop web HUD, 30/11)
            if (shieldStep != 0) view.ShieldArt = view.ShieldArt + shieldStep;
            else if (!HeroHeadLayer.ShiftHeld())
            {
                if (InputAdapter.Pressed(GameKey.TierUp)) { tier++; changed = true; }
                if (InputAdapter.Pressed(GameKey.TierDown)) { tier--; changed = true; }
            }
            if (InputAdapter.Pressed(GameKey.Enhance)) { enh = !enh; changed = true; }
            if (HeroHeadLayer.CycleKeyPressed()) view.HairStyle = view.HairStyle + 1; // H: next hairstyle (not saved; online it goes to the server via SyncHairStyleOnline)
            if (HeroHeadLayer.DyeKeyPressed()) view.HairDye = view.HairDye + 1; // Shift+H: next hair dye (layered heads, local only)
            if (HeroHeadLayer.FaceKeyPressed()) view.FaceStyle = view.FaceStyle + 1; // Ctrl+H: next face style (Trickster modular test skin, local only)
            if (HeroHeadLayer.EyeKeyPressed()) view.EyeColor = view.EyeColor + 1; // Ctrl+Shift+H: next eye (iris) colour, local only
            if (!changed) return;
            view.SetGear(tier, enh); // debug look override until the equipment changes again
            RefreshGearLabel();
        }

        /// <summary>HUD gear line: the equipped weapon (+ offhand) names, or the debug look picked with Q / E / R.</summary>
        public void RefreshGearLabel()
        {
            if (view == null) return;
            if (view.DebugLook)
            {
                gearLabel = "Debug look: " + view.TierName + (view.Enhanced ? " (enhanced)" : "") + "   [Q/E tier, R enhance]";
                return;
            }
            Item w = rpg.GetEquipped(Slots.Weapon), o = rpg.GetEquipped(Slots.Offhand);
            gearLabel = (w != null ? EnhanceStats.DisplayName(w) : "No weapon") + (o != null ? " + " + EnhanceStats.DisplayName(o) : "") + "   [B] inventory   [Q/E/R] debug look";
        }
    }
}
