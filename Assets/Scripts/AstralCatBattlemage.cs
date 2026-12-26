using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Purple cat Battlemage (Astral Kin, design = top-middle of docs/reference/art-direction/astral-kin-style-bible/6animal/designa6animal.png)
    /// drawn from two ChatGPT sheets in Resources/Sprites/astral-kin/ (22/12/2026, cut by Tools/astral-cat-battlemage-sheet-cut.py):
    /// battlemage-cat-actions.png 4x4 (rows: down, right, up = idle, step A, step B, guard; row 4 = the two playful tricks ChatGPT
    /// directed: "crystal play" = peek at the staff crystal, pounce + giggle; "tail tickle" = tail tip tickles the nose, big sneeze)
    /// and battlemage-cat-attack.png 3x3 (rows down, right, up; columns wind-up / chant / release). Left = right row mirrored.
    /// Same cut rules as AstralFoxArcher: each pose is boxed around its OWN figure (never the whole grid cell), pivot on the feet,
    /// scale normalised so every pose stands as tall as the static figure.
    /// </summary>
    sealed class AstralCatBattlemage
    {
        const int Down = 0, Side = 4, Up = 8, Cute = 12, Cast = 16; // pose index bases
        // Standing height (ear tips -> soles) in sheet pixels; FigureHeight = the static battlemage-cat.png (same as the fox, 405).
        // Dark detailed-costume sheet 22/12/2026 (user's designa6animal cat, Tools/astral-cat-dark-actions-assemble.py): actions idle 269 px
        // (R6 282, old soft 267, Mechanic-style V3 275); attack heights are per row (rowHeight in the constructor).
        const float ActionHeight = 269f, FigureHeight = 405f;
        readonly Sprite[] poses = new Sprite[25];
        readonly SpriteRenderer body;
        // Skill-specific pose sheets keyed by skill id (BM01 Arcane Cleave V2.0: 8 frames x down / right / up, timeline driven; add a JSON per skill).
        readonly AstralKinSkillPoses skillPoses;
        HeroController owner;
        float gait, rest, next = 5f;
        bool sneezeTrick;

        public static AstralCatBattlemage Create(SpriteRenderer body, float ppu)
        {
            var actions = Resources.Load<Texture2D>("Sprites/astral-kin/battlemage-cat-actions");
            var attack = Resources.Load<Texture2D>("Sprites/astral-kin/battlemage-cat-attack");
            if (actions == null || attack == null) { Debug.LogWarning("[ZenoniaProto] cat battlemage sheets missing"); return null; }
            var cat = new AstralCatBattlemage(body, ppu, actions, attack);
            // Same ink outline as the Mechanic rabbit (AstralRabbit.shader + AstralIdleInk.cginc); without it the cat's outer line read
            // thin next to the rabbit in game. Unsupported shader -> plain sprite material (paint only).
            // Anime redraw 22/12/2026: the cat now carries its own thin coloured line art like the design, and side by side in game
            // (plans/reports/f7-cat-rabbit-style/anime/game/ink- vs noink-crop-1to1.png) the extra ink ring only darkened the edge toward
            // the old "cartoon" look -> default OFF (plain sprite material); `--cat-ink-on` brings the ring back for comparison.
            string[] args = Bootstrap.LaunchArgs ?? System.Environment.GetCommandLineArgs();
            bool inkOff = System.Array.IndexOf(args, "--cat-ink-on") < 0;
            var shader = inkOff ? null : Resources.Load<Shader>("Shaders/AstralCat");
            if (shader != null && shader.isSupported) body.sharedMaterial = cat.inkMaterial = new Material(shader);
            cat.SyncInk();
            return cat;
        }

        Material inkMaterial;
        Sprite inkSprite;
        readonly float ppu;

        /// <summary>Frame clip + ink weight for the sprite now shown (same formula as AstralRabbitMechanic); call after every sprite change.</summary>
        void SyncInk()
        {
            Sprite art = body.sprite;
            if (inkMaterial == null || art == null || art == inkSprite) return;
            inkSprite = art;
            Rect r = art.rect;
            float w = art.texture.width, h = art.texture.height;
            inkMaterial.SetVector("_Frame", new Vector4(r.xMin / w, r.yMin / h, r.xMax / w, r.yMax / h));
            inkMaterial.SetVector("_InkPad", new Vector4(0, 0, 400 * art.pixelsPerUnit / (ppu * h), .5f));
        }

        AstralCatBattlemage(SpriteRenderer body, float ppu, Texture2D actions, Texture2D attack)
        {
            this.body = body;
            this.ppu = ppu;
            // Boxes / feet measured on the source PNG in its own pixels (srcW = its width: actions 1672 native since 22/12/2026, attack 1254;
            // top-left origin, x1 / y1 exclusive): own figure + fragments nearest to it + 4 px. k covers an import that downsizes the texture.
            void Cut(int i, Texture2D sheet, int[] box, int footX, int sole, float height, float srcW)
            {
                float k = sheet.width / srcW;
                // +4 px more room round the measured box so the shader ink ring (up to ~5 sheet px at game zoom) is not cut by the quad
                float x0 = Mathf.Max(0, box[0] - 4), y0 = Mathf.Max(0, box[1] - 4);
                float w = Mathf.Min(srcW, box[2] + 4) - x0, h = Mathf.Min(srcW, box[3] + 4) - y0;
                var rect = new Rect(x0 * k, sheet.height - (y0 + h) * k, w * k, h * k);
                var pivot = new Vector2((footX - x0) / w, (y0 + h - sole) / h);
                poses[i] = Sprite.Create(sheet, rect, pivot, ppu * k * height / FigureHeight, 0, SpriteMeshType.FullRect);
            }
            // Rabbit-style (Mechanic rabbit rendering) redraw R6 22/12/2026, idle 282 px. Earlier sheets: .../battlemage-cat/old-soft-style/,
            // .../battlemage-cat/mechanic-style-v3-thick/ (docs/reference/art-direction/astral-kin-style-bible/)
            // ANIME redraw 22/12/2026 (user: the dark set read "cartoon" next to the anime design; ChatGPT option 2 picked by the user,
            // .../battlemage-cat/battlemage-cat-stride-3x3-anime-user-pick-chatgpt.png + ...-4x4-guard-cute-anime-chatgpt.png; dark cartoon
            // set + its numbers backed up in .../battlemage-cat/dark-cartoon/). Same layout as the dark sheet before it
            // (rows 1-3 cols 1-3 = the 3x3 stride sheet the user picked, guard column + cute row from the
            // 4x4 ChatGPT sheet), NATIVE pixels on a 1672 canvas (Tools/astral-cat-dark-actions-assemble.py; the first 1254 version shrank
            // the cells and looked blurry next to the rabbit), measured by Tools/astral-cat-measure-rgba-sheet.py. Each cell has its own
            // display height (aHeight, printed by the assemble tool). R6 numbers: backup sheet in .../battlemage-cat/rabbit-style-r6/.
            int[,] aFoot = { { 229, 630, 1032, 1456 }, { 203, 614, 1007, 1441 }, { 239, 644, 1043, 1453 }, { 232, 641, 1041, 1452 } };
            int[,] aSole = { { 386, 386, 386, 386 }, { 778, 778, 778, 778 }, { 1200, 1200, 1200, 1200 }, { 1640, 1640, 1640, 1640 } };
            float[,] aHeight = { { 375f, 375f, 375f, 285f }, { 358f, 358f, 358f, 284f }, { 375f, 375f, 375f, 280f }, { 285f, 285f, 285f, 285f } };
            int[][] aBox =
            {
                new[] { 79, 7, 394, 391 }, new[] { 488, 8, 798, 391 }, new[] { 888, 11, 1202, 391 }, new[] { 1349, 108, 1595, 391 },
                new[] { 73, 416, 349, 783 }, new[] { 477, 418, 745, 783 }, new[] { 875, 416, 1146, 783 }, new[] { 1339, 504, 1571, 783 },
                new[] { 75, 821, 382, 1205 }, new[] { 478, 814, 772, 1205 }, new[] { 880, 810, 1179, 1205 }, new[] { 1338, 921, 1567, 1205 },
                new[] { 119, 1357, 353, 1645 }, new[] { 530, 1353, 754, 1645 }, new[] { 921, 1355, 1161, 1645 }, new[] { 1327, 1352, 1572, 1645 },
            };
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++) Cut(r * 4 + c, actions, aBox[r * 4 + c], aFoot[r, c], aSole[r, c], aHeight[r, c], 1672f);
            // Release (column 3) down / up: the stepping boot reaches 8 px below the planted one, so the sole = the row's planted line
            // (else the whole body hops 8 px up on the release frame).
            // Rabbit-style attack R2 22/12/2026: ChatGPT drew the rows at slightly different scales, so each row gets its own
            // standing height, matched by eye on a game-scale strip so the HEAD equals the idle head of that facing
            // (plans/reports/f7-cat-rabbit-style/game-scale-idle-vs-attack.png). Old soft sheet: 300 for every row.
            // Dark detailed-costume attack 22/12/2026 (battlemage-cat-attack-dark-chatgpt.png, hue pulled 282 -> 274 by
            // Tools/astral-cat-dark-attack-prepare.py, native 1254 px). Drawn at the 3x3 stride sheet's scale, so each row's height =
            // that facing's idle stand in the actions sheet (aHeight column 0). R6: { 320, 318, 330 }.
            // ANIME attack 22/12/2026 (battlemage-cat-attack-anime-chatgpt.png, hue already 274): row heights = the anime actions idles.
            float[] rowHeight = { 375f, 358f, 375f };
            int[,] cFoot = { { 214, 619, 1022 }, { 195, 604, 985 }, { 233, 628, 1016 } };
            int[,] cSole = { { 384, 384, 384 }, { 774, 774, 774 }, { 1202, 1202, 1202 } };
            int[][] cBox =
            {
                new[] { 78, 10, 370, 389 }, new[] { 472, 9, 775, 389 }, new[] { 885, 15, 1172, 395 },
                new[] { 71, 420, 337, 780 }, new[] { 468, 420, 748, 779 }, new[] { 846, 426, 1240, 776 },
                new[] { 75, 828, 361, 1206 }, new[] { 477, 825, 767, 1208 }, new[] { 891, 793, 1141, 1219 },
            };
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++) Cut(Cast + r * 3 + c, attack, cBox[r * 3 + c], cFoot[r, c], cSole[r, c], rowHeight[r], 1254f);
            body.sprite = poses[Down];
            // ChatGPT BM01 pose sheets are drawn at the actions sheet's pixel scale (idle 267 px tall), cut by Tools/cut-astral-kin-skill-poses.py
            skillPoses = AstralKinSkillPoses.Load(ppu, FigureHeight, "Data/astral-kin/skill-poses/battlemage-cat-bm01-arcane-cleave");
        }

        static float Pulse(float t, float start, float duration)
        {
            float u = Mathf.Clamp01((t - start) / duration);
            return 4 * u * (1 - u);
        }

        public void Draw(HeroController hero, bool moving)
        {
            int dir = hero.Facing; // 0 down, 1 up, 2 left, 3 right
            int row = dir == 0 ? Down : dir == 1 ? Up : Side;
            int castRow = dir == 0 ? 0 : dir == 1 ? 2 : 1;
            owner = hero;
            Sprite skill = skillPoses != null ? skillPoses.Frame(hero, castRow, moving) : null;
            if (skill != null)
            {
                // Skill pose (timeline driven, hard frame cuts, no breathing / squash: the drawing carries the motion); left = right mirrored
                rest = 0; next = 5; gait = 0;
                body.sprite = skill;
                SyncInk();
                float side = dir == 2 ? -1 : 1, shift; Vector2 sc;
                Vector3 pos = Vector3.zero;
                if (!skillPoses.Motion(out shift, out sc)) sc = Vector2.one;
                else // VisualRoot motion (ChatGPT BM01 R2): lean along the aim, 70 % of it on up / down; the gameplay root never moves
                {
                    float u = shift * GameConfig.TileUnits;
                    pos = dir == 0 ? new Vector3(0f, -0.7f * u, 0f) : dir == 1 ? new Vector3(0f, 0.7f * u, 0f) : new Vector3(side * u, 0f, 0f);
                }
                body.transform.localPosition = pos;
                body.transform.localRotation = Quaternion.identity;
                body.transform.localScale = new Vector3(side * sc.x, sc.y, 1f);
                skillPoses.PublishTip(hero, castRow, body.transform);
                return;
            }
            if (skillPoses != null) skillPoses.PublishTip(hero, castRow, body.transform); // clears the tip once the pose ended
            int frame = row;
            float y = 0, turn = 0, stretch = 1, x = 0;
            bool attacking = hero.IsBasicAttacking;
            bool still = !moving && !attacking && !hero.IsCasting && !hero.IsDead && hero.Riding == null;
            if (!still || row != Down) { rest = 0; next = 5; }
            if (!moving || attacking) gait = 0;
            if (attacking)
            {
                // Wind-up: staff pulled to the chest, then the free palm turns to the crystal (chant); the release (step in,
                // staff head aimed) holds through Active, and Recover eases back through the guard pose (actions column 4).
                float t = hero.BasicAttackProgress;
                ComboPhase phase = hero.BasicAttackPhase;
                int col = phase == ComboPhase.Windup ? (t < .45f ? 0 : 1) : 2;
                frame = Cast + castRow * 3 + col;
                if (phase == ComboPhase.Recover && t > .6f) frame = row + 3;
                if (phase == ComboPhase.Windup && col == 1) stretch = 1 + .02f * Mathf.Sin(t * 40f); // chant shiver
                if (col == 2 && phase != ComboPhase.Recover) stretch = 1 + .03f * (1 - Mathf.SmoothStep(0, 1, t * 2.5f)); // kick on release
            }
            else if (moving)
            {
                gait = Mathf.Repeat(gait + Time.deltaTime / .55f, 1);
                int phase = (int)(4 * gait);
                frame += phase == 0 ? 1 : phase == 2 ? 2 : 0;
                y = 6 * Mathf.Pow(Mathf.Sin(gait * 2 * Mathf.PI), 2);
                turn = 1.2f * Mathf.Sin(gait * 2 * Mathf.PI);
            }
            else if (still)
            {
                stretch += .011f * Mathf.Sin(Time.time * 3.2f); // breathing
                if (row == Down)
                {
                    rest += Time.deltaTime;
                    float t = rest - next;
                    if (t >= 2.8f) { sneezeTrick = !sneezeTrick; next = rest + 7; }
                    else if (t >= 0 && !sneezeTrick)
                    {
                        // Crystal play: peek at the little crystal by the staff (wiggle-ready lean), pounce, touch it and giggle.
                        frame = t < 1.1f ? Cute : t < 2.4f ? Cute + 1 : Down;
                        turn = -3f * Pulse(t, .1f, 1f) + 2f * Pulse(t, 1.6f, .7f);
                        x = 2.5f * Mathf.Sin(t * 22f) * Pulse(t, .55f, .5f); // hip wiggle before the pounce
                        y = 12 * Pulse(t, 1.05f, .3f);
                        stretch -= .04f * Pulse(t, 1.0f, .12f) - .02f * Pulse(t, 1.7f, .5f);
                    }
                    else if (t >= 0)
                    {
                        // Tail tickle: the tail tip brushes the nose (cross-eyed stare, tiny tremble), then a big sneeze.
                        frame = t < 1.3f ? Cute + 2 : t < 2.3f ? Cute + 3 : Down;
                        x = 1.2f * Mathf.Sin(t * 30f) * Pulse(t, .8f, .5f);
                        stretch -= .035f * Pulse(t, 1.15f, .2f);                 // inhale squash
                        y = 9 * Pulse(t, 1.3f, .28f);                             // sneeze hop
                        turn = 4f * Pulse(t, 1.3f, .35f);
                    }
                }
            }
            body.sprite = poses[frame];
            SyncInk();
            float sign = dir == 2 ? -1 : 1;
            Transform tr = body.transform;
            float px = 1f / body.sprite.pixelsPerUnit;
            tr.localPosition = new Vector3(x * px * 1.3f, y * px * 1.3f, 0);
            tr.localRotation = Quaternion.Euler(0, 0, sign * turn);
            tr.localScale = new Vector3(sign, stretch, 1);
        }

        public void Release()
        {
            foreach (var s in poses) if (s != null) Object.Destroy(s);
            if (inkMaterial != null) Object.Destroy(inkMaterial); // the body object is destroyed with it (AstralKinDemo.ReleaseFigure)
            if (skillPoses != null) skillPoses.Release(owner);
        }
    }
}
