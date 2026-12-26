using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Grey wolf Assassin (twin daggers) drawn from two ChatGPT sheets in Resources/Sprites/astral-kin/ (22/12/2026, chat in
    /// docs/reference/art-direction/astral-kin-style-bible/assassin-wolf/chat-url.txt):
    /// assassin-wolf-actions.png 4x4 (rows: down, right, up = idle, step A, step B, sneaky crouch; row 4 = the two playful idle
    /// tricks ChatGPT chose: peek-a-boo behind the scarf (hide, wink) and tickled by his own tail (cross-eyed, sneeze))
    /// and assassin-wolf-attack.png 3x3 (rows down, right, up; columns wind-up, X slash, follow-through).
    /// Left = the right-facing row mirrored. Each pose is cut by its OWN figure box (not the grid cell) and stands on its feet.
    /// </summary>
    sealed class AstralWolfAssassin
    {
        const int Down = 0, Side = 4, Up = 8, Cute = 12, Slash = 16; // pose index bases
        // Standing height (ears -> soles) in sheet px of the actions idle; the attack sheet is drawn 1.285x bigger (head match).
        const float ActionHeight = 229f, AttackHeight = 229f * 1.285f, FigureHeight = 404f; // FigureHeight = assassin-wolf.png still
        readonly Sprite[] poses = new Sprite[25];
        readonly SpriteRenderer body;
        float gait, rest, next = 5f;
        bool sneezeTrick;

        public static AstralWolfAssassin Create(SpriteRenderer body, float ppu)
        {
            var actions = Resources.Load<Texture2D>("Sprites/astral-kin/assassin-wolf-actions");
            var attack = Resources.Load<Texture2D>("Sprites/astral-kin/assassin-wolf-attack");
            if (actions == null || attack == null) { Debug.LogWarning("[ZenoniaProto] wolf assassin sheets missing"); return null; }
            return new AstralWolfAssassin(body, ppu, actions, attack);
        }

        AstralWolfAssassin(SpriteRenderer body, float ppu, Texture2D actions, Texture2D attack)
        {
            this.body = body;
            // Boxes / feet measured on the 1254 px sheets (top-left origin, x1 / y1 exclusive): alpha components of the pose's own
            // figure + stray fragments assigned to the nearest figure, + 4 px; no foreign pixels inside any box.
            void Cut(int i, Texture2D sheet, int[] box, int footX, int sole, float height)
            {
                float k = sheet.width / 1254f;
                float x0 = box[0], y0 = box[1], w = box[2] - box[0], h = box[3] - box[1];
                var rect = new Rect(x0 * k, sheet.height - (y0 + h) * k, w * k, h * k);
                var pivot = new Vector2((footX - x0) / w, (y0 + h - sole) / h);
                poses[i] = Sprite.Create(sheet, rect, pivot, ppu * k * height / FigureHeight, 0, SpriteMeshType.FullRect);
            }
            int[] aFoot = { 182, 479, 782, 1083, 188, 476, 781, 1082, 179, 479, 780, 1088, 184, 482, 782, 1088 };
            int[] aSole = { 281, 280, 279, 279, 576, 575, 576, 575, 889, 888, 888, 887, 1204, 1204, 1204, 1205 };
            int[][] aBox =
            {
                new[] { 80, 48, 257, 286 }, new[] { 376, 45, 566, 285 }, new[] { 686, 44, 861, 284 }, new[] { 972, 78, 1187, 284 },
                new[] { 68, 345, 240, 581 }, new[] { 363, 346, 572, 580 }, new[] { 672, 345, 869, 581 }, new[] { 973, 372, 1177, 580 },
                new[] { 97, 658, 255, 894 }, new[] { 398, 659, 564, 893 }, new[] { 695, 659, 863, 893 }, new[] { 980, 679, 1188, 892 },
                new[] { 79, 965, 263, 1209 }, new[] { 380, 967, 563, 1209 }, new[] { 692, 966, 860, 1209 }, new[] { 977, 984, 1170, 1210 },
            };
            for (int i = 0; i < 16; i++) Cut(i, actions, aBox[i], aFoot[i], aSole[i], ActionHeight);
            int[] sFoot = { 231, 617, 1024, 244, 627, 1022, 229, 635, 1023 };
            int[] sSole = { 366, 368, 371, 757, 756, 759, 1176, 1180, 1181 };
            int[][] sBox =
            {
                new[] { 90, 70, 374, 371 }, new[] { 503, 68, 726, 373 }, new[] { 914, 70, 1117, 376 },
                new[] { 80, 470, 353, 762 }, new[] { 475, 474, 788, 761 }, new[] { 891, 474, 1153, 764 },
                new[] { 95, 878, 367, 1181 }, new[] { 520, 844, 729, 1185 }, new[] { 918, 880, 1133, 1186 },
            };
            for (int i = 0; i < 9; i++) Cut(Slash + i, attack, sBox[i], sFoot[i], sSole[i], AttackHeight);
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
            int slashRow = dir == 0 ? 0 : dir == 1 ? 2 : 1;
            int frame = row;
            float y = 0, turn = 0, stretch = 1;
            bool attacking = hero.IsBasicAttacking;
            bool still = !moving && !attacking && !hero.IsCasting && !hero.IsDead && hero.Riding == null;
            if (!still || row != Down) { rest = 0; next = 5; }
            if (!moving || attacking) gait = 0;
            if (attacking)
            {
                // Wind-up (low, arms open) -> X slash on Active -> follow-through holds through Recover.
                ComboPhase phase = hero.BasicAttackPhase;
                float t = hero.BasicAttackProgress;
                int col = phase == ComboPhase.Windup ? 0 : phase == ComboPhase.Active ? 1 : 2;
                frame = Slash + slashRow * 3 + col;
                if (col == 1) stretch = 1 + .04f * (1 - Mathf.SmoothStep(0, 1, t * 3f)); // snap of the lunge
            }
            else if (moving)
            {
                gait = Mathf.Repeat(gait + Time.deltaTime / .5f, 1);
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
                        // Peek-a-boo: ducks into the red scarf (only the eyes show), then pops out with a wink and a fang grin.
                        frame = t < .1f ? Down : t < 1.35f ? Cute : t < 2.5f ? Cute + 1 : Down;
                        stretch -= .05f * Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .1f) / .25f)) * (t < 1.35f ? 1 : 0);
                        turn = t < 1.35f ? 1.5f * Mathf.Sin(t * 7) * Mathf.Clamp01(t * 3) : 0; // hiding sway
                        y = 12 * Pulse(t, 1.35f, .3f); // the pop
                        stretch += .04f * Pulse(t, 1.35f, .25f);
                    }
                    else if (t >= 0)
                    {
                        // Tail tickle: the tail tip brushes the nose (cross-eyed wobble), a breath in, then the sneeze jolts him back.
                        frame = t < 1.4f ? Cute + 2 : t < 2.4f ? Cute + 3 : Down;
                        turn = t < 1.1f ? 1.8f * Mathf.Sin(t * 11) : -3f * Pulse(t, 1.1f, .3f) + 4.5f * Pulse(t, 1.4f, .45f);
                        stretch += .035f * Pulse(t, 1.05f, .35f) - .06f * Pulse(t, 1.4f, .22f);
                        y = 7 * Pulse(t, 1.42f, .28f);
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

        public void Release()
        {
            foreach (var s in poses) if (s != null) Object.Destroy(s);
        }
    }
}
