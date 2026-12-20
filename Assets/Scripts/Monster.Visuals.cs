using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>Monster sprite / bar presentation.</summary>
    public partial class Monster
    {
        const int WalkCell = 192, AttackCell = 256, SheetRows = 4; // rows: 0 down, 1 up, 2 left, 3 right (the facing code)
        const float IdleFrameMs = 260f; // 4-frame breathing loop of an optional idle sheet (1.04 s a cycle)
        const int BlinkEveryLoops = 2;  // an "-idle-blink" sheet closes the eyes once every 2nd idle loop...
        const float BlinkMs = 520f;     // ...from the start of frame 2 for ~0.5 s (frames 2-3), then the open-eyed idle again (13/12 user: 170 ms "nhắm xong mở lại lẹ vậy")

        /// <summary>TEST `--test-idle-down-only` (DevStartConfig.TestIdleDownOnly): the two redrawn Frost Hollow monsters always show idle-down.</summary>
        bool IdleDownOnlyTest { get { return (def.Sheet == "frostSlime" || def.Sheet == "spectralWolf") && DevStartConfig.TestIdleDownOnly(); } }
        const string SheetFolder = "Sprites/monsters/";

        /// <summary>
        /// Loads the walk and attack sheets. A missing sheet would not crash (Render draws nothing, SpriteSheet logs an error), but the monster would be
        /// invisible, so a definition with a FallbackSheet draws that one tinted until its own walk sheet exists in the 4-row layout. Its own walk sheet
        /// without an attack sheet just plays no attack frames.
        /// </summary>
        void LoadSheets()
        {
            string sheet = def.File;
            bool hasFallback = def.FallbackSheet != null;
            int walkCell = def.WalkCellPx, attackCell = def.AttackCellPx; // own art: the def's cell sizes (event bosses: 384 / 512 cells at doubled pixels per unit, so a cell covers the same world size)
            if (hasFallback && !SheetUsable(def.File, walkCell)) { sheet = def.FallbackSheet; artTint = def.FallbackTint; walkCell = WalkCell; attackCell = AttackCell; }
            walk = SpriteSheet.Grid(SheetFolder + sheet, walkCell, walkCell, GameConfig.FramePpu * walkCell / WalkCell, new Vector2(0.5f, 0f));
            // Optional standing loop in the walk layout (Mire Hydra Queen v2, 2026-11-19): drawn while the monster stands, the walk sheet only while it moves.
            if (Resources.Load<Texture2D>(SheetFolder + sheet + "-idle") != null)
                idle = SpriteSheet.Grid(SheetFolder + sheet + "-idle", walkCell, walkCell, GameConfig.FramePpu * walkCell / WalkCell, new Vector2(0.5f, 0f));
            // Optional blink (Sunshore beach set, 13/12/2026: the user wants the idle to change the eyes, closed like Sandy Puffle's attack frame 2)
            if (idle != null && Resources.Load<Texture2D>(SheetFolder + sheet + "-idle-blink") != null)
                idleBlink = SpriteSheet.Grid(SheetFolder + sheet + "-idle-blink", walkCell, walkCell, GameConfig.FramePpu * walkCell / WalkCell, new Vector2(0.5f, 0f));
            if (hasFallback && Resources.Load<Texture2D>(SheetFolder + sheet + "-attack") == null) return;
            // Attack cells keep the feet 1/8 of the cell above the bottom (256 cell: 224 px down, 512 cell: 448 px down) => pivot 0.125.
            attack = SpriteSheet.Grid(SheetFolder + sheet + "-attack", attackCell, attackCell, GameConfig.FramePpu * attackCell / AttackCell, new Vector2(0.5f, 32f / AttackCell));
        }

        /// <summary>True when the sheet exists and slices into all the facing rows (a smaller sheet leaves whole facings invisible).</summary>
        public static bool SheetUsable(string sheet, int cell)
        {
            Texture2D tex = Resources.Load<Texture2D>(SheetFolder + sheet);
            if (tex == null) return false;
            if (tex.height / cell >= SheetRows && tex.width >= cell) return true;
            Debug.LogWarning("[ZenoniaProto] Resources/" + SheetFolder + sheet + ".png is " + tex.width + "x" + tex.height + ", expected " + cell * 4 + "x" + cell * 4 + " (4x4 cells of " + cell + "): using the fallback sheet");
            return false;
        }

        /// <summary>Attack frame index (0..3) like the web renderer, or -1 when not striking.</summary>
        int AttackIndex()
        {
            if (swing != null) return SwingAttackIndex(swing); // weapon monsters: paced round the strike instant (Monster.Swing.cs)
            if (state == State.Windup) return timer > def.WindupMs * 0.5f ? 0 : 1;
            if (state == State.Cooldown)
            {
                float elapsed = def.CooldownMs - timer;
                if (elapsed >= 0f && elapsed < RecoveryMs) return 2 + Mathf.FloorToInt(elapsed / (RecoveryMs * 0.5f));
            }
            return -1;
        }

        /// <summary>
        /// Hit reaction: with effects on the sprite flashes pure white via the SpriteFlash shader (held through the hit-stop freeze)
        /// and jitters a little; off = the old red tint.
        /// </summary>
        float flashLen = FeelConfig.FlashMs, flashCap = FeelConfig.FlashMaxAmount; // set per hit (HitFx)

        // Keep the authoritative feet and attack slots unchanged. Only ease apart
        // overlapping non-attacking sprites within a fraction of their hit width.
        float beachOffset, beachGoal, nextBeachSample;
        float BeachSpacing()
        {
            if (!VisualPresetManager.AnimeLight || homeZone == null || def.IsBoss ||
                state != State.Idle && state != State.Chase)
            {
                beachGoal = beachOffset = nextBeachSample = 0;
                return 0;
            }
            if (Time.time >= nextBeachSample)
            {
                nextBeachSample = Time.time + .12f;
                float push = 0;
                foreach (var other in homeZone.Monsters)
                {
                    if (!other || other == this || other.IsDying) continue;
                    float dx=x-other.x, dy=y-other.y;
                    if (Mathf.Abs(dy)>18 || Mathf.Abs(dx)>34) continue;
                    float span=Mathf.Min(34, (CrowdRadius+other.CrowdRadius)*1.28f);
                    float overlap=span-Mathf.Sqrt(dx*dx+dy*dy*2.2f);
                    if (overlap<=0) continue;
                    float side=Mathf.Abs(dx)>.5f ? Mathf.Sign(dx) : GetInstanceID()<other.GetInstanceID() ? -1 : 1;
                    push+=side*overlap*.44f;
                }
                float cap=Mathf.Min(5f,def.HitW*.32f);
                beachGoal=Mathf.Clamp(push,-cap,cap);
            }
            beachOffset=Mathf.MoveTowards(beachOffset,beachGoal,Time.deltaTime*29f);
            return beachOffset;
        }

        void ApplyHitReaction(float alpha)
        {
            bool fx = FeelConfig.FxOn && flash > 0f;
            Color tint = StatusTint * artTint;
            body.color = !fx && flash > 0f ? new Color(1f, 0.55f, 0.55f, alpha) : new Color(tint.r, tint.g, tint.b, alpha);
            FeelMaterials.SetFlash(body, fx ? Mathf.Clamp01(flash / (flashLen * 0.6f)) : 0f, flashCap);
            float jitter = fx && !def.IsBoss ? (Time.frameCount % 2 == 0 ? FeelConfig.HitJitterUnits : -FeelConfig.HitJitterUnits) : 0f; // a boss is too heavy to jitter (it is not shoved either)
            body.transform.localPosition = new Vector3(jitter + SwingShiftX() + BeachSpacing(), AirLift(), 0f); // + swing coil / lunge / shudder (Monster.Swing.cs)
            ApplyImpactSquash();
        }

        // Impact squash (Battlemage Meteor Knuckle V4 "squash & stretch", client view only): flattened on contact, rebounds taller, settles.
        // On the skill clock (GameClock.Dt) so a hit-stop holds the squash.
        float squashAge = -1f, squashAmount;
        const float SquashMs = 200f;

        /// <summary>Squashes the sprite on a heavy hit: `amount` 0.2 = 20 % flatter at the contact (a boss gets half).</summary>
        public void ImpactSquash(float amount)
        {
            if (headless || body == null) return;
            squashAge = 0f;
            squashAmount = def.IsBoss ? amount * 0.5f : amount;
        }

        void ApplyImpactSquash()
        {
            if (squashAge < 0f) return;
            squashAge += GameClock.Dt * 1000f;
            float t = squashAge, sy;
            if (t < 35f) sy = 1f - squashAmount * Mathf.SmoothStep(0f, 1f, t / 35f);                        // flatten in 35 ms
            else if (t < 70f) sy = 1f - squashAmount;                                                        // hold (reads through the hit-stop)
            else if (t < 130f) sy = Mathf.Lerp(1f - squashAmount, 1f + 0.4f * squashAmount, Mathf.SmoothStep(0f, 1f, (t - 70f) / 60f));   // rebound taller
            else if (t < SquashMs) sy = Mathf.Lerp(1f + 0.4f * squashAmount, 1f, Mathf.SmoothStep(0f, 1f, (t - 130f) / 70f));
            else { sy = 1f; squashAge = -1f; }
            float sx = 1f / Mathf.Sqrt(sy);                                                                // keep the volume
            body.transform.localScale = new Vector3(DrawScale * sx, DrawScale * sy, 1f);
        }

        void Render()
        {
            if (headless) return;
            int order = GameConfig.OrderBase(y);
            float alpha = 1f;
            if (state == State.Dying)
            {
                alpha = 1f - Mathf.Clamp01(deathTimer / FadeMs);
                if (alpha <= 0f) { body.enabled = false; shadow.enabled = false; barBack.enabled = false; barFill.enabled = false; SetRoFootLabel(false); return; }
            }
            Sprite[] attackRow = SpriteSheet.Row(attack, facing);
            // Only vary the resting artwork. Keep simulation and combat facing intact.
            int view = facing;
            float idleTime = animTimer;
            if (VisualPresetManager.SoftWorld && state == State.Idle && !def.IsBoss && !def.IsWanted && idle != null)
            {
                int seed = (Mathf.RoundToInt(home.x * 13) ^ Mathf.RoundToInt(home.y * 31)) & 1023;
                int variant = (seed * 37 % 101) % 5;
                if (variant < 2) view = 2 + variant;
                idleTime += seed * 7f;
            }
            Sprite[] walkRow = SpriteSheet.Row(walk, facing);
            int ai = proxy ? proxyAttack : AttackIndex();
            UpdateSwingFx(ai); // glint / trail of a weapon swing (Monster.Swing.cs)
            bool wantedCasting = state == State.Telegraph || state == State.Execute; // skill telegraph / impact: Monster.WantedTelegraphVisuals.cs
            Sprite s = null;
            if (wantedCasting && TryWantedCastFrame(out s)) { }
            else if (wantedCasting && attackRow != null && attackRow.Length > 0) s = attackRow[0]; // no dedicated cast row: a plain striking pose
            // 2026-11-15 (docs/reference/combo-knockback-chatgpt.md): a hit no longer swaps the windup / strike / follow-through pose for the standing
            // frame (that hid the 350 ms warning); the white flash and jitter still play over it. Idle / walking monsters still show the standing frame.
            else if (ai >= 0 && attackRow != null && ai < attackRow.Length) s = attackRow[ai];
            else if (walkRow != null && walkRow.Length > 0)
            {
                bool still = state == State.Idle || state == State.Cooldown || state == State.Windup;
                Sprite[] idleRow = still ? SpriteSheet.Row(idle, view) : null;
                if (idleRow != null && idleRow.Length > 0)
                {
                    int k = Mathf.FloorToInt(idleTime / IdleFrameMs), f = k % idleRow.Length;
                    s = idleRow[f];
                    // blink: every BlinkEveryLoops-th loop shows the eyes-closed art for BlinkMs from the start of frame 2, then the
                    // open idle again (~0.5 s closed in every ~2.1 s). The -idle-blink sheet is closed-eyed in every cell by design; only this beat uses it.
                    Sprite[] blinkRow = idleBlink != null ? SpriteSheet.Row(idleBlink, view) : null;
                    float loopStart = (k / idleRow.Length) * idleRow.Length * IdleFrameMs, intoClosed = idleTime - loopStart - IdleFrameMs; // closed span starts at frame 2
                    bool blinkBeat = (k / idleRow.Length) % BlinkEveryLoops == BlinkEveryLoops - 1 && intoClosed >= 0f && intoClosed < BlinkMs; // may span frames 2-3 (body keeps moving)
                    if (blinkBeat && blinkRow != null && f < blinkRow.Length && blinkRow[f] != null) s = blinkRow[f];
                }
                else s = walkRow[still ? 0 : Mathf.FloorToInt(animTimer / WalkFrameMs) % walkRow.Length];
            }
            if (IdleDownOnlyTest && idle != null && idle.Length > 0 && idle[0] != null && idle[0].Length > 0) s = idle[0][0]; // TEST flag: always the idle-down redraw
            body.sprite = VisualPresetManager.Resolve(s, body);
            ApplyHitReaction(alpha);
            body.sortingOrder = order + 3;
            shadow.sortingOrder = order;
            shadow.color = new Color(1f, 1f, 1f, 0.3f * alpha);
            UpdateStatusOverlays(order);

            bool showBar = state != State.Dying && hp < def.Hp;
            if (UiScreens.UseNew(UiScreen.Boss)) { SetRoFootLabel(false); RenderPaperBar(order, showBar); return; } // Adventure Paper frames, boss name and cast tab: Monster.PaperOverheadBar.cs
            if (paperBar) ClearPaperBar();
            if (UiStyle.Ro && !def.IsBoss && !def.IsWanted) // RO Soft HP bar + "Lv.N Name" under the feet (Monster.RoFootLabel.cs): only the target / a monster you just hit, unless Settings shows all (MonsterLabelPrefs, 22/11)
            {
                barBack.enabled = barFill.enabled = false;
                if (MonsterLabelPrefs.Shows(this, hitByMeAt)) RenderRoFootLabel(); else SetRoFootLabel(false);
                return;
            }
            SetRoFootLabel(false);
            barBack.enabled = showBar; barFill.enabled = showBar;
            if (def.UsesSkills && state != State.Dying)
            {
                float wantedTop = def.BodyHeightUnits * DrawScale + 2f + AirLift();
                RenderWantedCastBar(order, wantedTop);
                RenderWantedEnragedIcon(order, wantedTop + 3f);
            }
            if (showBar)
            {
                float top = def.BodyHeightUnits * DrawScale + 2f + AirLift();
                barBack.transform.localPosition = new Vector3(-7f, top, 0f);
                barBack.transform.localScale = new Vector3(14f, 2f, 1f);
                barFill.transform.localPosition = new Vector3(-7f, top, 0f);
                barFill.transform.localScale = new Vector3(14f * BarHp / def.Hp, 1.4f, 1f);
                barBack.sortingOrder = order + 6;
                barFill.sortingOrder = order + 7;
            }
        }

        /// <summary>Painted body height on screen, world units (RenderScale included): CameraFollow frames a Wanted Boss by it.</summary>
        public float DrawnHeight { get { return def.BodyHeightUnits * DrawScale; } }

        /// <summary>Picture scale: the def's RenderScale x the map's unit scale (Sunshore v2 draws units 1.5x, MapUnitScale). Foot collision keeps def.RenderScale.</summary>
        float DrawScale { get { return def.RenderScale * MapUnitScale.Current; } }

        /// <summary>True when a hero standing at `feet` is drawn behind this monster's body (north of its feet, inside its drawn sprite): the 5x Wanted
        /// Boss hides the heroes on its far side, so NameTags leaves their names off instead of stacking them on the boss.</summary>
        public bool HidesHeroAt(Vector2 feet)
        {
            if (body == null || !body.enabled || feet.y <= y) return false;
            Bounds b = body.bounds;
            float headY = feet.y + 18f; // the hero's head: hidden when it is under the body too
            return feet.x >= b.min.x && feet.x <= b.max.x && headY >= b.min.y && headY <= b.max.y;
        }

        /// <summary>Highest a damage number starts above the feet, world units (1.5 hero frames).</summary>
        const float NumberLiftCap = 36f;

        /// <summary>The monster your own hero hit last, and when (Time.time); read by TargetMarker.</summary>
        public static Monster LastHitByMe;
        public static float LastHitByMeAt;
        float hitByMeAt = -99f; // Time.time of this monster's last hit by your own hero: MonsterLabelPrefs shows its label for a moment

        /// <summary>Hit presentation shared by the real hit (authority) and the replayed MonsterHit event (client): white flash, damage number, sparks.</summary>
        /// <summary>petKind: 0 = the hero's own hit, 1 = a pet's basic attack (teal #66D5D0, small), 2 = a pet's skill (pale gold #FFD77A); pet hits never shake, stop or mark the target (ChatGPT Lần 8).</summary>
        void HitFx(int dmg, Vector2 knockVel, bool crit, bool finisher, bool quietFx, bool otherPlayer = false, int petKind = 0)
        {
            bool fx = FeelConfig.FxOn;
            // Only your own hits flash / jitter the monster (2026-11-17): with 40 players on a boss, everyone's hits kept it white and shaking non-stop.
            if (!otherPlayer && petKind == 0)
            {
                // Warrior player (lock-target slash, 22/11 V2): a short, whiter flash (65 ms, up to 0.7) reads as the impact without a white blob
                bool sharp = fx && LocalPlayer.Hero != null && LocalPlayer.Hero.LocksTarget;
                flashLen = sharp ? WarriorSlashFeel.FlashMs : FeelConfig.FlashMs;
                flashCap = sharp ? WarriorSlashFeel.FlashCap : FeelConfig.FlashMaxAmount;
                flash = fx ? flashLen : HitFlashMs;
            }
            float bodyH = def.BodyHeightUnits * DrawScale;
            // Numbers sit above a normal monster's head, but a big boss (Wanted: 4.5 hero bodies) would push them off the top of the screen:
            // cap the lift at NumberLiftCap so they pop around its chest, near the hero hitting it (how ARPGs show damage on huge bosses).
            bodyH = Mathf.Min(bodyH, NumberLiftCap);
            Color c = crit ? new Color(1f, 0.85f, 0.2f) : finisher ? new Color(1f, 0.69f, 0.23f) : Color.white;
            if (petKind != 0) { if (!otherPlayer || PetViewPrefs.ShowOthers) DamageNumber.Spawn(x, y + bodyH + 2f, dmg.ToString(), petKind == 2 ? new Color(1f, 0.84f, 0.48f) : new Color(0.4f, 0.84f, 0.82f), false, false, otherPlayer); return; } // a pet's number (DamageNumberKind.Pet): its own colour, beside the owner's, no sparks
            if (otherPlayer) DamageNumber.Spawn(x, y + bodyH + 4f, dmg.ToString(), Color.white, false, false, true); // another player's hit: small, white, half alpha
            else
            {
                LastHitByMe = this; LastHitByMeAt = hitByMeAt = Time.time; // TargetMarker: the monster you are fighting
                // Multi-hit numbers (SkillHitSplit, 21/11): a skill hit pops as several numbers summing to dmg; the HP bar steps down with them.
                float partDelay, partInterval;
                int[] parts = DamageNumber.SpawnOwnHit(x, y + bodyH + 4f, dmg, crit, finisher, quietFx, hp <= 0f, this, out partDelay, out partInterval);
                ShowBarParts(parts, partDelay, partInterval);
            }
            ImpactFx.Spawn(x, y + bodyH * 0.5f, knockVel, crit, finisher, null, quietFx);
        }
    }
}
