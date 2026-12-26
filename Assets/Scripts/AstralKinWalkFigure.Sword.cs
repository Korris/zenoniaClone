using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Warrior sword layer of the Astral Kin test hero (14/12/2026, Tools/build-astral-kin-sword.py, json `sword`). ChatGPT (이은창) designed
    /// the sword and the holding pose (Spec V1.1 / V1.2): right hand always; screen angle grip -> tip per direction and walk frame; DOWN /
    /// RIGHT the sword is in FRONT of the body with the fingers (the body's own fist pixels, hand sheet) drawn over the grip; UP / walking LEFT it
    /// is BEHIND the body, which covers the grip. Never mirrored. Same sprite and size for idle and walk and for every race; the idle-down
    /// figure uses its race's fist point + finger overlay.
    /// </summary>
    public sealed partial class AstralKinWalkFigure
    {
        [Serializable] class SwordDir { public string dir, handSheet; public bool front; public float idleAngle; public float[] angles, hands; }
        [Serializable] class SwordIdle { public string race, handOverlay; public float[] hand; public float angle; }
        [Serializable] class SwordData { public string sprite; public float[] pivot; public SwordDir[] dirs; public SwordIdle[] idle; }

        Sprite swordSprite;
        readonly Sprite[] lionPaint = new Sprite[10];
        Sprite wingBlade, sunBlade;
        bool checkedWingSun;
        bool loadedLionPaint, royalBlade;

        Sprite PaintedLionBlade(int tier)
        {
            if ((uint)tier >= lionPaint.Length) return null;
            if (tier >= 8)
            {
                if (!checkedWingSun)
                {
                    checkedWingSun = true;
                    var art = Resources.Load<Texture2D>("Sprites/astral-kin/weapons/lion-wing-sun");
                    if (art)
                    {
                        // Grip centres measured on the 1254 px sheet. Leave room for the pommels.
                        float xScale = art.width / 1254f, yScale = art.height / 1254f;
                        wingBlade = Sprite.Create(art,new Rect(122*xScale,24*yScale,420*xScale,1220*yScale),
                            new Vector2(.5f,186f/1220f),ppu*yScale,0,SpriteMeshType.FullRect);
                        sunBlade = Sprite.Create(art,new Rect(620*xScale,24*yScale,480*xScale,1228*yScale),
                            new Vector2(.5f,190f/1228f),ppu*yScale,0,SpriteMeshType.FullRect);
                    }
                }
                var finalBlade = tier == 8 ? wingBlade : sunBlade;
                if (finalBlade) return finalBlade;
            }
            if (!loadedLionPaint)
            {
                loadedLionPaint = true;
                var atlas = Resources.Load<Texture2D>("Sprites/astral-kin/weapons/lion-royal-ten");
                if (!atlas) return null;
                float sx = atlas.width / 1254f, sy = atlas.height / 1254f;
                // The two rows have different hilt positions. Pivots are glove
                // centres measured from the upper left of the source sheet.
                int[] x = {144,384,621,863,1102,144,384,621,857,1101};
                for (int i=0;i<10;i++)
                {
                    bool upper = i<5;
                    float top = upper ? 44 : 644, bottom = upper ? 540 : 1156;
                    float grip = upper ? 460 : 1075;
                    var rect = new Rect((x[i]-111)*sx, atlas.height-bottom*sy,222*sx,(bottom-top)*sy);
                    lionPaint[i] = Sprite.Create(atlas,rect,new Vector2(.5f,(bottom-grip)/(bottom-top)),
                        ppu*sy,0,SpriteMeshType.FullRect);
                }
            }
            return lionPaint[tier];
        }

        /// <summary>Only Astral Kin (anime) weapons (user 22/12/2026: "chỉ xài vũ khí thuộc về anime"; the human greatsword set is gone): the lion
        /// holds its painted blade of the equipped tier (lion-royal-ten 0-7, lion-wing-sun 8-9), the other races their own json sword.
        /// Hidden while the hero holds no weapon or hides held gear (riding).</summary>
        void ShowBlade(HeroRenderer view)
        {
            bool on = view != null && view.AnimalBladeOn;
            bool lion = species == "lion";
            Sprite painted = lion && on ? PaintedLionBlade(view.AnimalBladeTier) : null;
            royalBlade = painted != null;
            sword.sprite = !on ? null : painted ? painted : Display(swordSprite);
            SetBladePalette(lion);
            if (lionBlade) lionBlade.SetFloat("_Royal",royalBlade ? 1f : 0f);
            float scale = 1f;
            // Grip-to-tip length in figure pixels. Combat range is independent.
            if (painted) scale = (painted == sunBlade ? 330f : painted == wingBlade ? 292f : 205f) / (ppu * painted.bounds.max.y);
            sword.transform.localScale = Vector3.one * scale;
        }
        Material lionBlade, plainBlade;
        void SetBladePalette(bool lion)
        {
            if (lion && !lionBlade)
            {
                Shader shader = Resources.Load<Shader>("Shaders/LionGreatsword");
                if (!shader || !shader.isSupported) return;
                lionBlade = new Material(shader);
            }
            if (lion && sword.sharedMaterial != lionBlade)
            {
                plainBlade = sword.sharedMaterial;
                sword.sharedMaterial = lionBlade;
            }
            else if (!lion && lionBlade && sword.sharedMaterial == lionBlade)
                sword.sharedMaterial = plainBlade;
        }
        internal void ReleaseBladePalette()
        {
            ReleaseLionCut();
            ReleaseInferno();
            if (wingBlade) UnityEngine.Object.Destroy(wingBlade);
            if (sunBlade) UnityEngine.Object.Destroy(sunBlade);
            foreach (Sprite art in lionPaint) if (art) UnityEngine.Object.Destroy(art);
            if (lionBlade) UnityEngine.Object.Destroy(lionBlade);
        }
        readonly SwordDir[] swordDirs = new SwordDir[4];
        readonly Sprite[][] fingers = new Sprite[4][];
        SwordIdle swordIdle;
        Sprite idleFingers;
        // Keep the extended tip just above the sand in the resting poses.
        float CarryAngle(float angle)
        {
            if (!sword.sprite || sword.sprite == swordSprite) return angle;
            float reach = sword.sprite.bounds.max.y * sword.transform.localScale.y;
            float clearance = Mathf.Max(0, sword.transform.localPosition.y - .2f);
            float limit = Mathf.Acos(-Mathf.Clamp01(clearance / Mathf.Max(.01f, reach))) * Mathf.Rad2Deg;
            if (sword.sprite == sunBlade)
            {
                // The asymmetric point sits 148 px to the right of the grip on the source.
                float offset = 148f / 1038f;
                float tipLength = reach * Mathf.Sqrt(1f + offset * offset);
                limit = 90f + Mathf.Asin(Mathf.Clamp01(clearance / tipLength)) * Mathf.Rad2Deg
                    - Mathf.Atan(offset) * Mathf.Rad2Deg;
            }
            return Mathf.Clamp(Mathf.DeltaAngle(0f, angle), -limit, limit);
        }

        static float EaseRange(float t, float start, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, t));

        // All angles stay on one signed branch. Never wrap through the back
        // of the character when recovering from a cut.
        float lastCutTime = -10f, cutStart, lastCutAngle, lastCutLength = 1f, lastCutPhase = 1;
        int cutView = -1;

        void PoseCut(int v, int d, float p, float carry)
        {
            float sign = d == 2 ? -1 : 1;
            bool profile = d >= 2;
            float pitch = v == 1 || v == 7 ? 26 : v == 3 || v == 5 ? -30 : 0;
            // A single diagonal cut, mirrored for the two profiles.
            float ready = d == 0 ? -114 : d == 1 ? 52 : sign * (54 + pitch * .55f);
            float load = d == 0 ? -91 : d == 1 ? 86 : sign * (15 + pitch * .65f);
            float contact = d == 0 ? -170 : d == 1 ? 5 : sign * (86 + pitch);
            float follow = d == 0 ? -213 : d == 1 ? -32 : sign * (105 + pitch);
            if (p < lastCutPhase || cutView != v || Time.time-lastCutTime > .12f)
                cutStart = cutView == v ? Mathf.Lerp(lastCutAngle, carry, EaseRange(Time.time-lastCutTime,.10f,.36f)) : carry;
            lastCutPhase = p;
            cutView = v;
            lastCutTime = Time.time;
            float a = Mathf.Lerp(cutStart,load,EaseRange(p,0,.155f));
            // Keep the 30% contact in sync with WarriorSlashFeel's hit stop.
            a = Mathf.Lerp(a,contact,EaseRange(p,.155f,.30f));
            a = Mathf.Lerp(a,follow,EaseRange(p,.30f,.45f));
            lastCutAngle = Mathf.Lerp(a,ready,EaseRange(p,.50f,.98f));
            float extent = EaseRange(p,.14f,.30f)-EaseRange(p,.43f,.84f);
            lastCutLength = 1 - (profile ? .05f : .34f)*extent
                - .08f*(EaseRange(p,0,.14f)-EaseRange(p,.14f,.30f));
            sword.transform.localScale = Vector3.Scale(sword.transform.localScale,new Vector3(1,lastCutLength,1));
            sword.transform.localRotation = Quaternion.Euler(0,0,-lastCutAngle);
        }

        // Reuse only timing from the combat controller. The eight Animal stride poses
        // supply the planted foot, stepping foot, sleeve, wrist, mane and cape.
        void DrawSwing(HeroController me, int order)
        {
            if (wasIdleMats) { RestoreIdleMaterials(); wasIdleMats = false; }
            wasIdle = false;
            if (idleFront != null) idleFront.enabled = false;
            attackBody.enabled = legs.enabled = false;
            bool cast = me.AnimalThrowMs >= 0;
            int v = me.ViewDir8;
            int d = cast || v == 0 ? 0 : v == 4 ? 1 : v >= 5 ? 2 : 3;
            float p = cast ? me.AnimalThrowMs * .001f :
                me.View.RigPhase >= 0 ? me.View.RigPhase : me.BasicAttackProgress;
            if (!cast && royalBlade && DrawLionCut(me,v,d,p,order)) return;
            float wind = cast ? EaseRange(p, 0, .15f) - EaseRange(p, .15f, .26f)
                              : EaseRange(p, 0, .14f) - EaseRange(p, .14f, .30f);
            float hit = cast ? EaseRange(p, .14f, .27f) - EaseRange(p, .32f, .65f)
                             : EaseRange(p, .16f, .30f) - EaseRange(p, .44f, .86f);
            float catchWeight = cast ? EaseRange(p, 2.35f, 2.66f) - EaseRange(p, 2.66f, 2.95f) : 0;
            float weight = hit - wind * .62f - catchWeight * .5f;
            float side = d == 2 ? -1 : 1;
            int f = Mathf.RoundToInt(1 + 3 * wind + 5 * hit + 2 * catchWeight);
            // The right hand retreats at stride 2, then extends through 3-6.
            // Avoid cycling back through the retreat pose during recovery.
            if (!cast && d == 3)
                f = wind > .65f ? 2 : hit > .78f ? 6 : hit > .5f ? 5 : hit > .18f ? 3 : 1;
            f = Mathf.Clamp(f, 0, bodies[d].Length - 1);
            Frame anchors = frames[d][f];
            Vector3 scale = new Vector3(1 + .035f * hit, 1 - .055f * (wind + hit), 1);
            Quaternion lean = Quaternion.Euler(0, 0, -side * weight * 6);
            Vector3 offset = Vector3.zero;
            if (!cast)
            {
                float lunge = WarriorSlashFeel.Lunge(p * 400, 400);
                offset = Quaternion.Euler(0, 0, v * 45f) * Vector3.down * lunge;
            }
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
            head.transform.localRotation = Quaternion.Euler(0, 0, -side * weight * 3);
            head.sortingOrder = order + 7;
            tail.sprite = Display(tails[d]);
            tail.enabled = tail.sprite != null;
            tail.transform.localPosition = Place(Local(anchors.hip));
            tail.transform.localScale = Vector3.one;
            tail.transform.localRotation = Quaternion.Euler(0, 0, side * weight * 14 + SpeciesSway * Mathf.Sin(Time.time * 4));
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
            float guard = CarryAngle(swordDirs[d].idleAngle);
            if (!cast) { PoseCut(v,d,p,guard); return; }
            cutView = -1;
            sword.transform.localRotation = Quaternion.Euler(0,0,-Mathf.LerpAngle(guard,290,wind+catchWeight)-hit*35);
        }

        internal SpriteRenderer HeldSword => sword;
        SpriteRenderer sword, hand;

        void LoadSword(string race)
        {
            SwordData s = data.sword;
            if (s == null || s.dirs == null || s.pivot == null) return;
            Texture2D t = LoadArt(s.sprite);
            if (t == null) return;
            swordSprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(s.pivot[0] / t.width, 1f - s.pivot[1] / t.height), ppu);
            foreach (SwordDir sd in s.dirs)
            {
                int i = Array.IndexOf(DirOrder, sd.dir);
                if (i < 0) continue;
                swordDirs[i] = sd;
                Texture2D hs = string.IsNullOrEmpty(sd.handSheet) ? null : LoadArt(sd.handSheet);
                if (hs == null) continue;
                float k = hs.width / (data.cellW * 4f);
                fingers[i] = new Sprite[8];
                for (int f = 0; f < 8; f++)
                {
                    var r = new Rect((f % 4) * data.cellW * k, hs.height - (f / 4 + 1) * data.cellH * k, data.cellW * k, data.cellH * k);
                    fingers[i][f] = Sprite.Create(hs, r, new Vector2(data.feetX / data.cellW, (data.cellH - data.soleRow) / data.cellH), ppu * k);
                }
            }
            SetSwordRace(race);
        }

        void SetSwordRace(string race)
        {
            if (data.sword == null || data.sword.idle == null) return;
            swordIdle = Array.Find(data.sword.idle, x => x.race == race);
            idleFingers = null;
            Texture2D t = swordIdle == null ? null : LoadArt(swordIdle.handOverlay);
            if (t != null) idleFingers = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0f), ppu); // same pivot as the idle figure
        }

        void AttachSword(Transform root)
        {
            if (swordSprite == null) return;
            sword = ProceduralSprites.Child(root, "Sword", swordSprite);
            hand = ProceduralSprites.Child(root, "SwordFingers", null);
        }

        /// <summary>Sword on the right fist of the frame (or the idle figure's fist), its angle, front / behind, and the finger overlay.</summary>
        void UpdateSword(int d, int f, bool moving, bool standingDown, bool dead, int order)
        {
            if (sword == null) return;
            SwordDir sd = swordDirs[d];
            bool ok = sword.sprite != null && sd != null && !dead && (!standingDown || swordIdle != null);
            sword.enabled = ok;
            hand.enabled = false;
            if (!ok) return;
            float[] p = standingDown ? swordIdle.hand : new[] { sd.hands[2 * f], sd.hands[2 * f + 1] };
            float angle = standingDown ? swordIdle.angle : moving ? sd.angles[f] : sd.idleAngle;
            if (royalBlade && d >= 2) angle = (d == 2 ? -1 : 1) * (moving ? 115f + (sd.angles[f]-sd.angles[0])*.25f : 121f);
            // Side idles show the blade over the cape and under the near glove.
            bool leftIdle = !moving && d == 2 && leftIdleFist != null;
            bool rightIdle = !moving && d == 3 && rightIdleFist != null;
            if (leftIdle)
            {
                p[0] = 250f;
                p[1] = 345f;
            }
            // Centre of the closed F2 glove in the 420 x 470 cell, independent of walk offsets.
            if (rightIdle)
            {
                p[0] = 218.5f;
                p[1] = 340f;
            }
            sword.transform.localPosition = Local(p);
            sword.transform.localRotation = Quaternion.Euler(0f, 0f, -CarryAngle(angle)); // screen degrees clockwise from up -> Unity z counter-clockwise
            bool front = sd.front || leftIdle;
            sword.sortingOrder = front ? order + 5 : order + 3;
            Sprite fingersNow = standingDown ? idleFingers : fingers[d] != null ? fingers[d][f] : null;
            if (leftIdle) fingersNow = leftIdleFist;
            else if (rightIdle) fingersNow = rightIdleFist;
            if (front && fingersNow != null)
            {
                hand.sprite = Display(fingersNow);
                hand.transform.localPosition = Vector3.zero;
                hand.sortingOrder = order + 6;
                hand.enabled = true;
            }
        }
    }
}
