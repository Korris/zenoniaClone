using UnityEngine;

namespace ZenoniaProto
{
    public sealed partial class AstralKinWalkFigure
    {
        /// <summary>
        /// Twin Fang pose (concept docs/reference/warrior-twin-fang/twin-fang-concept-user.png), timed on the skill's two strike times
        /// (HeroController.TwinFangMs / TwinHitA / TwinHitB):
        ///  1. ready: drops into a low stance (body squashed, leaning back, a small step back), the blade drawn back low behind the hip;
        ///  2. cut A: lunges forward and the blade rises from low-behind through the front to high (the gold crescent);
        ///  3. cut B: a second push forward, the blade comes back down across the front (the blue cut that crosses it);
        ///  4. recover: back to the guard.
        /// The stride frames give the planted / stepping feet; angles are screen degrees clockwise from up (signed for the left profile).
        /// </summary>
        void DrawTwinFang(HeroController me, int order)
        {
            if (wasIdleMats) { RestoreIdleMaterials(); wasIdleMats = false; }
            wasIdle = false;
            if (idleFront != null) idleFront.enabled = false;
            attackBody.enabled = legs.enabled = false;
            float m = me.TwinFangMs, a = me.TwinHitA, b = me.TwinHitB, snap = me.TwinSnap;
            int v = me.ViewDir8;
            int d = v == 0 ? 0 : v == 4 ? 1 : v >= 5 ? 2 : 3;
            float side = d == 2 ? -1 : 1;

            float crouch = EaseRange(m, 0f, 150f) - EaseRange(m, a - 70f, a);
            float lungeA = EaseRange(m, a - 90f, a), lungeB = EaseRange(m, b - 80f, b);
            float back = EaseRange(m, snap - 120f, snap + HeroController.TwinRecoverMs); // holds the follow-through through the silence, lowers at the snap
            float push = (-3.5f * crouch + 7f * lungeA + 3.5f * lungeB) * (1f - back);              // units along the facing
            float weight = (-1.5f * crouch + 1.5f * lungeA + 0.8f * lungeB) * (1f - back);

            Vector3 offsetEarly = Quaternion.Euler(0, 0, v * 45f) * Vector3.down * push;
            if (DrawTwinPainted(d, m, a, b, snap, offsetEarly, order)) return; // ChatGPT pose sheet for this facing (else the stride-frame pose below)

            int f = m < a - 90f ? 2 : m < a + 60f ? 4 : m < b - 80f ? 5 : m < snap - 100f ? 6 : 1;
            f = Mathf.Clamp(f, 0, bodies[d].Length - 1);
            Frame anchors = frames[d][f];
            Vector3 scale = new Vector3(1f + 0.09f * crouch + 0.03f * lungeA, 1f - 0.2f * crouch + 0.02f * lungeA, 1f);
            Quaternion lean = Quaternion.Euler(0, 0, -side * weight * 7f);
            Vector3 offset = offsetEarly;
            Vector3 Place(Vector3 local) => offset + lean * Vector3.Scale(local, scale);

            body.enabled = head.enabled = true;
            body.sprite = Display(bodies[d][f]);
            body.transform.localPosition = offset;
            body.transform.localScale = scale;
            body.transform.localRotation = lean;
            body.sortingOrder = order + 4;
            head.sprite = Display(heads[d]);
            head.transform.localScale = Vector3.one;
            head.transform.localPosition = Place(Local(anchors.neck));
            head.transform.localRotation = Quaternion.Euler(0, 0, -side * weight * 3f);
            head.sortingOrder = order + 7;
            tail.sprite = Display(tails[d]);
            tail.enabled = tail.sprite != null;
            tail.transform.localPosition = Place(Local(anchors.hip));
            tail.transform.localScale = Vector3.one;
            tail.transform.localRotation = Quaternion.Euler(0, 0, side * weight * 16f + SpeciesSway * Mathf.Sin(Time.time * 4f));
            tail.sortingOrder = order + (tailFront[d] ? 8 : 2);

            UpdateSword(d, f, true, false, false, order);
            if (!sword.enabled) return;
            sword.transform.localPosition = Place(sword.transform.localPosition);
            if (hand.enabled)
            {
                hand.transform.localScale = scale;
                hand.transform.localRotation = lean;
                hand.transform.localPosition = offset;
            }
            cutView = -1; // the next basic cut starts from its own guard
            sword.transform.localRotation = Quaternion.Euler(0, 0, -TwinBladeAngle(d, side, m, a, b, snap));
        }

        // ChatGPT pose sheets (Tools/build-twin-fang-lion-sheet.py): full figure with the sword, 3x2 cells of 640 x 560, sole on y = 500,
        // drawn at the basic-attack sheets' density (512 px cell = the 470 px walk cell). Order: crouch, blade still behind, blade high,
        // reverse cut at the chest, blade low ahead, guard. Facings without a sheet (or other races) keep the stride-frame pose.
        const float TwinCellW = 640f, TwinCellH = 560f, TwinSole = 500f;
        Sprite[][] twinFrames;

        void LoadTwinFang()
        {
            twinFrames = new Sprite[4][];
            string[] names = { "down", "up", "left", "right" };
            float density = ppu * 512f / data.cellH;
            for (int d = 0; d < 4; d++)
            {
                Texture2D t = LoadArt("Sprites/astral-kin/twin-fang/warrior-" + species + "-twinfang-" + names[d] + "-3x2");
                if (t == null) continue;
                var f = new Sprite[6];
                for (int i = 0; i < 6; i++)
                {
                    var rect = new Rect((i % 3) * TwinCellW, t.height - (i / 3 + 1) * TwinCellH, TwinCellW, TwinCellH);
                    f[i] = Sprite.Create(t, rect, new Vector2(0.5f, (TwinCellH - TwinSole) / TwinCellH), density);
                }
                twinFrames[d] = f;
            }
        }

        /// <summary>Painted pose of the moment `m` (ms since cast; a / b = the two cut times), or false when this facing has no sheet.</summary>
        bool DrawTwinPainted(int d, float m, float a, float b, float snap, Vector3 offset, int order)
        {
            if (twinFrames == null) LoadTwinFang();
            Sprite[] tf = twinFrames[d];
            if (tf == null) return false;
            int f = m < a - 110f ? 0 : m < a - 40f ? 1 : m < b - 90f ? 2 : m < b - 10f ? 3 : m < snap - 90f ? 4 : 5; // 4 held through the silence, 5 = blade lowered as space snaps
            attackBody.sprite = Display(tf[f]);
            attackBody.enabled = true;
            attackBody.sortingOrder = order + 4;
            attackBody.transform.localPosition = offset;
            attackBody.transform.localScale = Vector3.one;
            body.enabled = legs.enabled = head.enabled = tail.enabled = false;
            if (sword != null) sword.enabled = false; // the painted figure holds its own blade
            if (hand != null) hand.enabled = false;
            cutView = -1;
            return true;
        }

        /// <summary>Blade angle of the Twin Fang pose: guard -> drawn back low -> rising cut A -> descending cut B -> guard.</summary>
        float TwinBladeAngle(int d, float side, float m, float a, float b, float snap)
        {
            float guard = CarryAngle(swordDirs[d].idleAngle);
            // drawn, top of cut A, end of cut B (side views; the front / back views sweep across the body instead)
            float drawn, high, low;
            if (d == 0) { drawn = -125f; high = -235f; low = -110f; }
            else if (d == 1) { drawn = 60f; high = -40f; low = 70f; }
            else { drawn = side * 215f; high = side * 40f; low = side * 160f; }
            float angle = Mathf.LerpAngle(guard, drawn, EaseRange(m, 0f, 150f));
            angle = Mathf.Lerp(angle, high, EaseRange(m, a - 110f, a + 30f));   // plain Lerp: the cut goes the long way, through the front
            angle = Mathf.Lerp(angle, low, EaseRange(m, b - 100f, b + 40f));
            return Mathf.LerpAngle(angle, guard, EaseRange(m, snap - 110f, snap + HeroController.TwinRecoverMs));
        }
    }
}
