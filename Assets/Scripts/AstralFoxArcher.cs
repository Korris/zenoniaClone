using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Fox Archer drawn from two ChatGPT sheets in Resources/Sprites/astral-kin/ (user 22/12/2026: the Archer must use them):
    /// archer-fox-actions.png 4x4 (rows: down, right, up = idle, step A, step B, aim; row 4 = cute idle poses: greet, hug tail,
    /// squeeze tail, apple surprise) and archer-fox-attack.png 3x3 (rows down, right, up; columns nock, full draw, release).
    /// Left = the right-facing row mirrored. Feet pivots were measured per cell, so every pose stands on the hero's feet.
    /// </summary>
    sealed class AstralFoxArcher
    {
        const int Down = 0, Side = 4, Up = 8, Cute = 12, Shot = 16; // pose index bases
        // Standing height (ears -> soles) in sheet pixels: the actions idle and the attack idle-like nock pose.
        const float ActionHeight = 293f, AttackHeight = 379f, FigureHeight = 401f; // FigureHeight = the approved static archer figure
        // Attack sheet feet (x per cell, sole y per row) on the 1254 px sheet: rows down / right / up, columns nock / full draw / release.
        static readonly int[,] sFoot = { { 239, 629, 1022 }, { 236, 629, 1037 }, { 227, 624, 1026 } };
        static readonly int[] sSole = { 390, 835, 1227 };
        // Arrow rest on the bow (bow grip, top of the bow fist, where the shaft lies) in the RELEASE cell of each row, measured on the
        // 1254 px sheet (fix 22/12/2026: the arrow appeared at the old human archer's muzzle, away from the fox's bow). Full-draw cells
        // agree within ~10 px for right / up: right (731,588), up (494,983); down full draw (630,222) holds the bow 35 px further left.
        static readonly Vector2[] ReleaseBow = { new Vector2(1064, 225), new Vector2(1131, 591), new Vector2(890, 987) };
        readonly Sprite[] poses = new Sprite[25];
        readonly SpriteRenderer body;
        float gait, rest, next = 5f;
        bool appleTrick;

        public static AstralFoxArcher Create(SpriteRenderer body, float ppu)
        {
            var actions = Resources.Load<Texture2D>("Sprites/astral-kin/archer-fox-actions");
            var attack = Resources.Load<Texture2D>("Sprites/astral-kin/archer-fox-attack");
            if (actions == null || attack == null) { Debug.LogWarning("[ZenoniaProto] fox archer sheets missing"); return null; }
            return new AstralFoxArcher(body, ppu, actions, attack);
        }

        AstralFoxArcher(SpriteRenderer body, float ppu, Texture2D actions, Texture2D attack)
        {
            this.body = body;
            // footX / sole and the cut boxes are measured on the 1254 px sheets (top-left origin, x1 / y1 exclusive).
            // Each box is the pose's OWN figure (alpha>0 components nearest to it) + 4 px: cutting the whole grid cell
            // also took the ear tips / feet of the neighbouring row (fox ear under the feet while shooting, 22/12/2026).
            void Cut(int i, Texture2D sheet, int[] box, int footX, int sole, float height)
            {
                float k = sheet.width / 1254f;
                float x0 = box[0], y0 = box[1], w = box[2] - box[0], h = box[3] - box[1];
                var rect = new Rect(x0 * k, sheet.height - (y0 + h) * k, w * k, h * k);
                var pivot = new Vector2((footX - x0) / w, (y0 + h - sole) / h);
                poses[i] = Sprite.Create(sheet, rect, pivot, ppu * k * height / FigureHeight, 0, SpriteMeshType.FullRect);
            }
            int[,] aFoot = { { 172, 485, 798, 1103 }, { 175, 481, 820, 1096 }, { 167, 471, 792, 1094 }, { 178, 482, 791, 1081 } };
            int[,] aSole = { { 297, 297, 297, 297 }, { 609, 607, 608, 609 }, { 922, 924, 924, 924 }, { 1241, 1241, 1241, 1241 } };
            int[][] aBox =
            {
                new[] { 37, 0, 276, 303 }, new[] { 357, 0, 589, 303 }, new[] { 665, 0, 903, 303 }, new[] { 969, 0, 1210, 303 },
                new[] { 33, 313, 265, 615 }, new[] { 347, 314, 577, 613 }, new[] { 659, 313, 897, 614 }, new[] { 942, 316, 1234, 615 },
                new[] { 70, 627, 272, 928 }, new[] { 388, 626, 584, 930 }, new[] { 686, 627, 897, 930 }, new[] { 972, 626, 1220, 929 },
                new[] { 30, 944, 285, 1246 }, new[] { 375, 940, 580, 1247 }, new[] { 682, 942, 890, 1246 }, new[] { 973, 932, 1199, 1247 },
            };
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++) Cut(r * 4 + c, actions, aBox[r * 4 + c], aFoot[r, c], aSole[r, c], ActionHeight);
            int[][] sBox =
            {
                new[] { 66, 6, 375, 395 }, new[] { 458, 6, 772, 395 }, new[] { 851, 6, 1180, 395 },
                new[] { 47, 419, 356, 786 }, new[] { 436, 421, 780, 787 }, new[] { 832, 422, 1156, 786 },
                new[] { 86, 811, 360, 1232 }, new[] { 476, 812, 759, 1232 }, new[] { 870, 812, 1174, 1233 },
            };
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++) Cut(Shot + r * 3 + c, attack, sBox[r * 3 + c], sFoot[r, c], sSole[r], AttackHeight);
            body.sprite = poses[Down];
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
            int shotRow = dir == 0 ? 0 : dir == 1 ? 2 : 1;
            int frame = row;
            float y = 0, turn = 0, stretch = 1;
            bool attacking = hero.IsBasicAttacking;
            bool still = !moving && !attacking && !hero.IsCasting && !hero.IsDead && hero.Riding == null;
            if (!still || row != Down) { rest = 0; next = 5; }
            if (!moving || attacking) gait = 0;
            if (attacking)
            {
                // Windup: nock, then full draw; the release pose holds through Active / Recover.
                float t = hero.BasicAttackProgress;
                ComboPhase phase = hero.BasicAttackPhase;
                int col = phase == ComboPhase.Windup ? (t < .45f ? 0 : 1) : 2;
                frame = Shot + shotRow * 3 + col;
                if (col == 2) stretch = 1 + .03f * (1 - Mathf.SmoothStep(0, 1, t * 2.5f)); // small kick on release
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
                    if (t >= 2.6f) { appleTrick = !appleTrick; next = rest + 7; }
                    else if (t >= 0 && !appleTrick)
                    {
                        // Wave hello, hug the tail, squeeze it with a happy squint, let go.
                        frame = t < .7f ? Cute : t < 1.2f ? Cute + 1 : t < 2.1f ? Cute + 2 : t < 2.4f ? Cute + 1 : Down;
                        y = 8 * Pulse(t, .05f, .3f);
                        stretch -= .03f * (Pulse(t, 1.25f, .35f) + Pulse(t, 1.65f, .35f));
                        turn = 2.5f * Pulse(t, 1.2f, .9f);
                    }
                    else if (t >= 0)
                    {
                        // An apple drops on the head: startled hop, frozen stare, shrug it off.
                        frame = t < .25f ? Down : t < 2.2f ? Cute + 3 : Down;
                        y = 14 * Pulse(t, .25f, .32f);
                        turn = -2f * Pulse(t, 1.6f, .5f);
                        stretch -= .04f * Pulse(t, .2f, .15f);
                    }
                }
            }
            body.sprite = poses[frame];
            float sign = dir == 2 ? -1 : 1;
            Transform tr = body.transform;
            float px = 1f / body.sprite.pixelsPerUnit;
            tr.localPosition = new Vector3(0, y * px * 1.3f, 0);
            tr.localRotation = Quaternion.Euler(0, 0, sign * turn);
            tr.localScale = new Vector3(sign, stretch, 1);
        }

        /// <summary>The bow's arrow rest on the release pose for `facing` (0 down, 1 up, 2 left, 3 right), from the feet, in the figure
        /// root's local units (left = the right row mirrored). AstralKinDemo.FoxBowNock turns it into a world point.</summary>
        public Vector2 BowRest(int facing)
        {
            int r = facing == 0 ? 0 : facing == 1 ? 2 : 1;
            Sprite s = poses[Shot + r * 3 + 2];
            float k = s.texture.width / 1254f / s.pixelsPerUnit;
            var local = new Vector2((ReleaseBow[r].x - sFoot[r, 2]) * k, (sSole[r] - ReleaseBow[r].y) * k);
            if (facing == 2) local.x = -local.x;
            return local;
        }

        public void Release()
        {
            foreach (var s in poses) if (s != null) Object.Destroy(s);
        }
    }
}
