using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// TEST PATH (14/12/2026, `--astral-hero warrior-lion|warrior-rabbit|warrior-fox`): the local hero drawn as the layered Astral Kin Warrior
    /// walk (Tools/build-astral-kin-walk.py, Resources/Data/astral-kin/warrior-walk.json `dirList`): one shared body sheet per direction
    /// (4 x 2 frames of cellW x cellH, feet centre at feetX, sole on soleRow) + the race head placed with its pivot on the frame's neck anchor
    /// + the race tail placed with its pivot on the frame's hip anchor (behind the body, in front when `tailFront`), tail swayed by code.
    /// 4 directions only (user 14/12): diagonals take left / right. Standing: the approved front idle and layered
    /// planted stances for the other three views. Sizes / sorting / shadows are those of AstralKinDemo's figure.
    /// The real hero pipeline (HeroLayered) should absorb this later.
    /// </summary>
    public sealed partial class AstralKinWalkFigure
    {
        [Serializable] class RaceLayer { public string race, headSprite, tailSprite; public float[] headPivot, tailPivot; public float headDx; public bool tailFront; }
        [Serializable] class Frame { public float[] neck, hip; }
        [Serializable] class Dir { public string dir, body; public Frame[] frames; public RaceLayer[] races; }
        [Serializable] class Data { public float cellW = 420, cellH = 470, feetX = 210, soleRow = 460, frameMs = 1000f / 15f, strideCellPx = 370; public Dir[] dirList; public SwordData sword; public IdleData idleDown, idleUp; }

        const float TailSwayDeg = 4f, TailSwayHz = 0.42f;
        static readonly string[] DirOrder = { "down", "up", "left", "right" }; // sim facing order: 0 down, 1 up, 2 left, 3 right

        readonly Data data;
        readonly float ppu;
        readonly Sprite[][] bodies = new Sprite[4][];
        readonly Sprite[][] attackFrames = new Sprite[4][];
        readonly Sprite[][] attackHeadFrames = new Sprite[4][];
        readonly Sprite[][] attackTailFrames = new Sprite[4][];
        readonly Sprite[] heads = new Sprite[4], tails = new Sprite[4];
        readonly bool[] tailFront = new bool[4];
        readonly Frame[][] frames = new Frame[4][];
        Sprite idleDown;
        SpriteRenderer body, head, tail, attackBody;
        float walkPhase; // fractional pose index, shared by body, head, tail and hand
        double lastMoved = -9;
        readonly bool logWalk = Array.IndexOf(Environment.GetCommandLineArgs(), "--astral-walk-log") >= 0;
        Vector2 lastFeet;
        const float StopAfter = 0.12f; // s without movement before standing: per-frame position jitter must not restart the cycle

        AstralKinWalkFigure(Data d, float ppu, string race, Sprite idleDown)
        {
            data = d; this.ppu = ppu; this.idleDown = idleDown;
            foreach (Dir dir in d.dirList)
            {
                int i = Array.IndexOf(DirOrder, dir.dir);
                Texture2D tex = LoadArt(dir.body);
                if (i < 0 || tex == null || dir.frames == null) continue;
                float k = tex.width / (d.cellW * 4f); // import may shrink the sheet: keep cell px units
                bodies[i] = new Sprite[dir.frames.Length];
                for (int f = 0; f < dir.frames.Length; f++)
                {
                    var r = new Rect((f % 4) * d.cellW * k, tex.height - (f / 4 + 1) * d.cellH * k, d.cellW * k, d.cellH * k);
                    bodies[i][f] = Sprite.Create(tex, r, new Vector2(d.feetX / d.cellW, (d.cellH - d.soleRow) / d.cellH), ppu * k);
                }
                frames[i] = dir.frames;
            }
            LoadAttackFrames(race);
            PreparePoses();
            LoadRace(race);
            LoadSword(race);
            LoadIdle(race);
        }

        /// <summary>Head + tail layers of one race for the 4 directions. False (and nothing changed) when any is missing.</summary>
        bool LoadRace(string race)
        {
            var h = new Sprite[4]; var t = new Sprite[4]; var front = new bool[4];
            foreach (Dir dir in data.dirList)
            {
                int i = Array.IndexOf(DirOrder, dir.dir);
                RaceLayer rl = i < 0 || dir.races == null ? null : Array.Find(dir.races, x => x.race == race);
                if (rl == null) return false;
                h[i] = Layer(rl.headSprite, rl.headPivot);
                t[i] = Layer(rl.tailSprite, rl.tailPivot);
                front[i] = rl.tailFront;
            }
            for (int i = 0; i < 4; i++) if (h[i] == null) return false;
            Array.Copy(h, heads, 4); Array.Copy(t, tails, 4); Array.Copy(front, tailFront, 4);
            species = race;
            return true;
        }

        /// <summary>Race switch in place (AstralKinRaceButton): new head / tail layers + idle-down figure, walk state kept.</summary>
        public bool SetRace(string race, Sprite newIdleDown)
        {
            if (!LoadRace(race)) return false;
            ClearBeachArt();
            if (idleData != null && !LoadIdleRace(race)) Debug.LogWarning("[ZenoniaProto] astral idle: no layered idle head / tail for " + race);
            LoadAttackFrames(race);
            if (newIdleDown != null) idleDown = newIdleDown;
            SetSwordRace(race);
            return true;
        }

        Sprite Layer(string path, float[] pivot)
        {
            Texture2D t = LoadArt(path);
            if (t == null || pivot == null || pivot.Length < 2) return null;
            // layer PNGs are < 2048 px, so they import at full size: pivot in their own pixels (top-left origin in the json)
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(pivot[0] / t.width, 1f - pivot[1] / t.height), ppu);
        }

        /// <summary>Null when the walk data or the race layers are missing (caller keeps the plain idle figure).</summary>
        public static AstralKinWalkFigure TryCreate(string figure, float ppu, Sprite idleDown)
        {
            if (figure == null || !figure.StartsWith("warrior-")) return null;
            TextAsset ta = Resources.Load<TextAsset>("Data/astral-kin/warrior-walk");
            Data d = ta != null ? JsonUtility.FromJson<Data>(ta.text) : null;
            if (d == null || d.dirList == null || d.dirList.Length == 0) return null;
            var w = new AstralKinWalkFigure(d, ppu, figure.Substring("warrior-".Length), idleDown);
            for (int i = 0; i < 4; i++) if (w.bodies[i] == null || w.heads[i] == null) { Debug.LogWarning("[ZenoniaProto] --astral-hero: walk layers missing for " + figure + " " + DirOrder[i]); return null; }
            return w;
        }

        /// <summary>Creates the three layer renderers under the figure root (the root already holds Shadow / Body).</summary>
        public void Attach(SpriteRenderer bodyRenderer)
        {
            body = bodyRenderer;
            Transform root = bodyRenderer.transform.parent;
            attackBody = ProceduralSprites.Child(root, "SwordAttack", null);
            head = ProceduralSprites.Child(root, "Head", heads[0]);
            tail = ProceduralSprites.Child(root, "Tail", tails[0]);
            legs = ProceduralSprites.Child(root, "PlantedLegs", null);
            AttachSword(root);
        }

        string species;
        float SpeciesSway => species == "fox" ? 7f : species == "rabbit" ? 2f : TailSwayDeg;
        /// <summary>Per frame: 4-way facing from the hero's view direction, frame from walk time, layers on the frame anchors.</summary>
        public void Update(HeroController me, bool moving, bool dead, int order)
        {
            DrawPose(me,moving,dead,order);
            if (cutView < 0 || me.AnimalSwing > 0) return;
            lastCutPhase = 1;
            float elapsed = Time.time - lastCutTime;
            if (elapsed >= .36f || dead || me.ViewDir8 != cutView || !sword || !sword.enabled ||
                me.Riding != null || me.AnimalThrowMs >= 0)
            {
                cutView = -1;
                return;
            }
            float carry = Mathf.DeltaAngle(sword.transform.localEulerAngles.z,0);
            float settle = EaseRange(elapsed,.10f,.36f);
            sword.transform.localRotation = Quaternion.Euler(0,0,-Mathf.Lerp(lastCutAngle,carry,settle));
            sword.transform.localScale = Vector3.Scale(sword.transform.localScale,new Vector3(1,Mathf.Lerp(lastCutLength,1,settle),1));
        }

        void DrawPose(HeroController me, bool moving, bool dead, int order)
        {
            if (maneInk) maneInk.enabled = false;
            if (coatInk) coatInk.enabled = false;
            if (tailInk) tailInk.enabled = false;
            bool soft = VisualPresetManager.SoftWorld;
            if (softLastFrame && !soft) ClearBeachArt();
            if (softLastFrame != soft)
                Debug.Log("[Sunshore] Warrior layers: " + (soft ? "F8 soft" : "F7 original"));
            softLastFrame = soft;
            if (!dead && me.Class?.Id == HeroClass.Warrior && me.Riding != null &&
                me.View != null && me.View.AnimalSeat(MountSet.For(me.Riding), out int row, out Vector2 seat)
                && DrawSeated(row, seat, order))
            {
                lastFeet = me.Position;
                lastMoved = -9;
                walkPhase = 0;
                return;
            }
            body.flipX = false;
            // The Warrior figure always plays its own sword poses (swing, Twin Fang, Inferno, Blade Cyclone throw) with its anime blade;
            // it no longer depends on the removed human greatsword layered set (22/12/2026).
            bool great = sword != null;
            if (sword != null) ShowBlade(me.View);
            if (!dead && great && species == "lion" && me.InfernoPose != null &&
                DrawInferno(me.InfernoPose,order))
            {
                lastFeet = me.Position;
                lastMoved = -9;
                walkPhase = 0;
                return;
            }
            if (great && !dead && me.TwinFangMs >= 0f)
            {
                DrawTwinFang(me, order); // AstralKinWalkFigure.TwinFang.cs
                lastFeet = me.Position;
                lastMoved = -9;
                return;
            }
            if (great && !dead && (me.AnimalSwing > 0 || me.AnimalThrowMs >= 0f))
            {
                DrawSwing(me, order);
                lastFeet = me.Position;
                lastMoved = -9;
                return;
            }
            int v = me.ViewDir8; // 0 down, 1 down-right, 2 right, 3 up-right, 4 up, 5 up-left, 6 left, 7 down-left
            int d = v == 0 ? 0 : v == 4 ? 1 : (v >= 5 ? 2 : 3);
            Vector2 feet = me.Position;
            if (lastFeet == Vector2.zero) lastFeet = feet;
            int n = bodies[d].Length;
            double now = Time.timeAsDouble;
            float elapsed = (float)(now - lastMoved);
            if (elapsed >= StopAfter) walkPhase = 0f;
            if (moving)
            {
                // Slow walks follow distance. At full speed hold each pose for at least
                // frameMs, even on 1.5x maps. Count time between position samples so
                // a 30 Hz movement tick still animates correctly on a 60/120 Hz display.
                float dt = elapsed >= StopAfter ? Time.deltaTime : elapsed;
                float byDistance = (feet - lastFeet).magnitude * ppu * n / data.strideCellPx;
                float byTime = dt * 1000f / data.frameMs;
                int previous = (int)walkPhase;
                walkPhase = (walkPhase + Mathf.Min(byDistance, byTime)) % n;
                lastMoved = now;
                if (logWalk && previous != (int)walkPhase)
                    Debug.Log($"Astral walk t={now:F4} pose={(int)walkPhase} feet={feet} render={Time.frameCount}");
            }
            lastFeet = feet;
            moving = now - lastMoved < StopAfter;
            bool standingDown = !moving && d == 0 && idleDown != null;
            int idleView = !moving && !dead && (d == 0 || d == 1) ? d : -1; // layered idle: down (front) and up (back) views
            bool attacking = !great && me.IsBasicAttacking && !dead && attackFrames[d] != null && attackHeadFrames[d] != null && attackTailFrames[d] != null;
            if (attacking)
            {
                float progress = me.BasicAttackProgress;
                int af = AttackFrame(progress);
                attackBody.sprite = Display(attackFrames[d][af]);
                attackBody.enabled = true;
                attackBody.sortingOrder = order + 4;
                Vector2 forward = d == 0 ? Vector2.down : d == 1 ? Vector2.up : d == 2 ? Vector2.left : Vector2.right;
                Vector3 attackOffset = (Vector3)(forward * AttackLunge(progress));
                attackBody.transform.localPosition = attackOffset;
                attackBody.transform.localScale = Vector3.one;
                body.enabled = legs.enabled = false;
                head.sprite = Display(attackHeadFrames[d][af]);
                head.enabled = true;
                head.sortingOrder = order + 3; // under the attack body so its collar and sword cross in front
                head.transform.localPosition = attackOffset;
                head.transform.localScale = Vector3.one;
                head.transform.localRotation = Quaternion.identity; // the idle may have tilted it
                wasIdle = false;
                if (idleFront != null) idleFront.enabled = false;
                if (wasIdleMats) { RestoreIdleMaterials(); wasIdleMats = false; }
                tail.sprite = Display(attackTailFrames[d][af]);
                tail.enabled = true;
                tail.sortingOrder = order + 8;
                tail.transform.localPosition = attackOffset;
                tail.transform.localRotation = Quaternion.identity;
                tail.transform.localScale = Vector3.one;
                if (sword != null) sword.enabled = false;
                if (hand != null) hand.enabled = false;
                return;
            }
            attackBody.enabled = false;
            attackBody.transform.localPosition = Vector3.zero;
            attackBody.transform.localScale = Vector3.one;
            int f = moving ? (int)walkPhase : 1;
            if (moving && !dead && DrawFlatWalk(d, f, order)) return; // R5 lion walk, one picture per frame (AstralKinWalkFigure.Flat.cs)
            bool passing = moving && d == 2 && f == 2;
            bool planted = !moving && d != 0;
            // Breathe around the sole pivot. Keep the rigid head, tail and grip
            // attached to their scaled anchors, without scaling the whole hero root.
            float rest = moving || dead ? 0f : Mathf.SmoothStep(0, 1, (elapsed - StopAfter) / .25f);
            float breath = rest * Mathf.Sin(Time.time * (2f * Mathf.PI / (idleView >= 0 ? 2f : 2.8f))); // idle down / up: ~2 s breath (user 16/12)
            float height = 1f + breath * (idleView >= 0 ? .015f : .016f); // idle down: breathing must read (user 16/12), only the upper body moves (warp)
            Vector3 stretch = new Vector3(1, height, 1);
            if (idleView >= 0 && UseIdleSet(idleView) && HasLayeredIdle) { idleCalm = me.MsSinceHurt > 5000f; UpdateLayeredIdle(order, height); return; } // shared body + race head / tail (Idle.cs)
            // Match the front lion's boot-to-clasp and crown-to-chin heights.
            // Keep the sole pivot, neck, tail and closed glove on the same body scale.
            bool lionProfile = planted && d >= 2 && species == "lion";
            if (lionProfile) stretch.y *= 1.065f;
            head.transform.localScale = lionProfile ? new Vector3(.985f,.93f,1f) : Vector3.one;
            wasIdle = false;
            head.transform.localRotation = body.transform.localRotation = Quaternion.identity; // the idle may have tilted / leaned them
            if (hand != null) hand.transform.localRotation = Quaternion.identity;
            if (idleFront != null) idleFront.enabled = false;
            if (wasIdleMats) { RestoreIdleMaterials(); wasIdleMats = false; }
            body.flipX = false;
            body.transform.localPosition = Vector3.zero;
            body.sprite = Display(standingDown ? idleDown : planted ? idleUpper[d] : passing ? passUpper : bodies[d][f]);
            body.transform.localScale = stretch;
            legs.enabled = !dead && (planted || passing);
            if (legs.enabled)
            {
                legs.sprite = Display(planted ? idleBoot[d] : passLegs);
                legs.sortingOrder = order + 3;
                legs.transform.localScale = stretch;
                legs.transform.localPosition = planted ? idleOffset[d] / ppu : Vector3.zero;
                if (lionProfile) legs.transform.localPosition = Vector3.Scale(legs.transform.localPosition,stretch);
            }
            head.enabled = tail.enabled = !dead && !standingDown; // the idle-down figure already has its head and tail
            body.enabled = !dead;
            body.sortingOrder = order + 4; // 0 shadow, 1 contact, 2 tail behind, 3 sword behind, 4 body, 5 sword front, 6 fingers, 7 head, 8 tail front
            UpdateSword(d, f, moving, standingDown, dead, order);
            if (sword != null && sword.enabled)
            {
                if (planted && d >= 2 && great && species == "lion" && me.InfernoPose != null &&
                    me.InfernoPose.Motion >= InfernoRest)
                {
                    float settle = EaseRange(me.InfernoPose.Motion,InfernoRest,3f);
                    var start = Quaternion.Euler(0,0,-CarryAngle(d == 2 ? -RestBlade : RestBlade));
                    sword.transform.localRotation = Quaternion.Slerp(start,sword.transform.localRotation,settle);
                }
                sword.transform.localPosition = Vector3.Scale(sword.transform.localPosition, stretch);
                if (hand.enabled)
                {
                    hand.transform.localScale = stretch;
                    if (hand.sprite == Display(rightIdleFist)) hand.transform.localPosition = sword.transform.localPosition;
                }
            }
            if (standingDown) return;
            Frame fr = frames[d][f];
            head.sprite = Display(heads[d]);
            head.transform.localPosition = Vector3.Scale(Local(fr.neck), stretch);
            head.sortingOrder = order + 7;
            tail.sprite = Display(tails[d]);
            tail.transform.localPosition = Vector3.Scale(Local(fr.hip), stretch);
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, SpeciesSway * Mathf.Sin(Time.time * TailSwayHz * 2f * Mathf.PI));
            tail.sortingOrder = tailFront[d] ? order + 8 : order + 2;
        }

        void LoadAttackFrames(string race)
        {
            string[] names = { "down", "up", "left", "right" };
            const float cell = 512f;
            float attackPpu = ppu * cell / data.cellH; // 512 px attack cells rendered at the 470 px walk-cell height
            Vector2 pivot = new Vector2(0.5f, (cell - 460f) / cell);
            for (int d = 0; d < names.Length; d++)
            {
                string root = "Sprites/astral-kin/attack/";
                Texture2D bodyTex = LoadArt(root + "warrior-common-swordattack-" + names[d] + "-3x2-v1");
                Texture2D headTex = LoadArt(root + "warrior-" + race + "-swordattack-" + names[d] + "-head-3x2-v1");
                Texture2D tailTex = LoadArt(root + "warrior-" + race + "-swordattack-" + names[d] + "-tail-3x2-v1");
                if (bodyTex == null || headTex == null || tailTex == null)
                {
                    Debug.LogWarning("[ZenoniaProto] Missing layered attack sheets for warrior-" + race + " " + names[d]);
                    attackFrames[d] = attackHeadFrames[d] = attackTailFrames[d] = null;
                    continue;
                }
                attackFrames[d] = AttackSprites(bodyTex, cell, pivot, attackPpu);
                attackHeadFrames[d] = AttackSprites(headTex, cell, pivot, attackPpu);
                attackTailFrames[d] = AttackSprites(tailTex, cell, pivot, attackPpu);
            }
        }

        static Sprite[] AttackSprites(Texture2D tex, float cell, Vector2 pivot, float ppu)
        {
            var sprites = new Sprite[6];
            for (int f = 0; f < sprites.Length; f++)
            {
                Rect r = new Rect((f % 3) * cell, tex.height - (f / 3 + 1) * cell, cell, cell);
                sprites[f] = Sprite.Create(tex, r, pivot, ppu);
            }
            return sprites;
        }

        static int AttackFrame(float progress)
        {
            // Get to the overhead pose quickly, then hold the actual cut and its follow-through long enough to read at 60 fps.
            if (progress < 0.08f) return 0;
            if (progress < 0.18f) return 1;
            if (progress < 0.30f) return 2;
            if (progress < 0.50f) return 3;
            if (progress < 0.74f) return 4;
            return 5;
        }

        static float AttackLunge(float progress)
        {
            // Brief recoil, then a clear forward drive through the cut, easing back into guard.
            if (progress < 0.16f) return -0.8f * Mathf.SmoothStep(0f, 1f, progress / 0.16f);
            if (progress < 0.30f) return Mathf.Lerp(-0.8f, 4.4f, Mathf.SmoothStep(0f, 1f, (progress - 0.16f) / 0.14f));
            if (progress < 0.50f) return 4.4f;
            if (progress < 0.84f) return Mathf.Lerp(4.4f, 0f, Mathf.SmoothStep(0f, 1f, (progress - 0.50f) / 0.34f));
            return 0f;
        }

        SpriteRenderer legs;
        readonly Sprite[] idleUpper = new Sprite[4], idleBoot = new Sprite[4];
        readonly Vector3[] idleOffset = new Vector3[4];
        Sprite passUpper, passLegs, leftIdleFist, rightIdleFist;

        void PreparePoses()
        {
            if (bodies[1] == null || bodies[2] == null || bodies[3] == null) return;
            // The original F2 has a lifted foot. Retain the planted foot,
            // arm and cape, and pair it with the other planted boot.
            // Follow the left-facing tunic and heel to exclude the brown patch under the cape.
            idleUpper[2] = Piece(2, 1, true, 0,470, 209,470, 209,396, 211,395, 219,376, 232,372, 248,365, 268,350, 282,354, 286,378, 286,470, 420,470);
            idleBoot[2] = Piece(2, 6, false, 204,410, 210,389, 219,366, 248,359, 256,383, 265,404, 265,413, 273,419, 273,470);
            idleOffset[2] = new Vector3(2, -2, 0);
            // F2 has a closed glove. Cover the grip with its original pixels, retaining the sole pivot.
            leftIdleFist = ClosedIdleFist(bodies[2][1], 229,338, 235,331, 251,325, 260,326,
                268,335, 270,347, 264,355, 244,365, 235,358);
            // The inward-facing glove is a separate 48 px layer centred on the grip.
            var glove = LoadArt("Sprites/astral-kin/walk/hand/warrior-idle-right-glove");
            if (glove != null)
                rightIdleFist = Sprite.Create(glove, new Rect(0, 0, glove.width, glove.height),
                    new Vector2(.5f, .5f), ppu * glove.width / 48f, 0, SpriteMeshType.FullRect);
            else Debug.LogWarning("Astral Warrior: missing idle right glove");
            idleUpper[3] = Piece(3, 1, true, 0,470, 144,470, 144,393, 170,383, 182,380, 197,395, 197,417, 202,418, 202,470, 420,470);
            idleBoot[3] = Piece(3, 2, false, 152,406, 171,366, 207,373, 211,406, 207,426, 234,447, 234,470);
            idleOffset[3] = new Vector3(-8, -2, 0);
            idleUpper[1] = Piece(1, 1, true, 0,470, 212,470, 212,411, 219,399, 241,395, 250,398, 250,470, 420,470);
            idleBoot[1] = Piece(1, 5, false, 191,470, 201,409, 202,388, 244,390, 249,442);
            idleOffset[1] = new Vector3(4, 0, 0);

            // LEFT F3 repeats F2's tucked boot. Use F7's passing legs under
            // F3's own belt and arm. Never swap hands or mirror the sword.
            int[] hem = { 0,337, 175,337, 198,348, 218,369, 236,365, 258,360, 266,361, 281,369, 295,377, 309,379, 312,470, 420,470 };
            passUpper = Piece(2, 2, true, hem);
            passLegs = Piece(2, 6, false, 0,335, 175,335, 198,346, 218,367, 236,363, 258,358, 266,359, 281,367, 295,375, 309,377, 312,470);
        }

        Sprite ClosedIdleFist(Sprite source, params int[] xy)
        {
            float k = source.rect.width / data.cellW;
            Sprite glove = Sprite.Create(source.texture, source.rect,
                new Vector2(data.feetX / data.cellW, 1f - data.soleRow / data.cellH),
                ppu * k, 0, SpriteMeshType.FullRect);
            int count = xy.Length / 2;
            var vertices = new Vector2[count];
            var indices = new ushort[3 * (count - 2)];
            for (int i = 0; i < count; i++)
            {
                vertices[i] = new Vector2(xy[2*i], data.cellH - xy[2*i+1]) * k;
                if (i < 2) continue;
                indices[3*(i-2)+1] = (ushort)(i-1);
                indices[3*(i-2)+2] = (ushort)i;
            }
            glove.OverrideGeometry(vertices, indices);
            return glove;
        }

        // One-time sprite meshes cut along an x-ordered seam in the authored
        // 420x470 cell. Both layers retain the original UVs and sole pivot.
        Sprite Piece(int dir, int frame, bool upper, params int[] seam)
        {
            Sprite source = bodies[dir][frame];
            float k = source.rect.width / data.cellW;
            Sprite part = Sprite.Create(source.texture, source.rect,
                new Vector2(data.feetX / data.cellW, 1f - data.soleRow / data.cellH),
                ppu * k, 0, SpriteMeshType.FullRect);
            var vertices = new Vector2[seam.Length];
            var indices = new System.Collections.Generic.List<ushort>();
            for (int i = 0; i < seam.Length; i += 2)
            {
                float x = seam[i] * k, y = (data.cellH - seam[i + 1]) * k;
                vertices[i] = new Vector2(x, upper ? source.rect.height : y);
                vertices[i+1] = new Vector2(x, upper ? y : 0);
                if (i == 0 || seam[i] == seam[i-2]) continue;
                if (vertices[i-2].y > vertices[i-1].y)
                    indices.AddRange(new ushort[] { (ushort)(i-2), (ushort)i, (ushort)(i-1) });
                if (vertices[i].y > vertices[i+1].y)
                    indices.AddRange(new ushort[] { (ushort)(i-1), (ushort)i, (ushort)(i+1) });
            }
            part.OverrideGeometry(vertices, indices.ToArray());
            return part;
        }

        Vector3 Local(float[] p) { return new Vector3((p[0] - data.feetX) / ppu, (data.soleRow - p[1]) / ppu, 0f); }
    }
}
