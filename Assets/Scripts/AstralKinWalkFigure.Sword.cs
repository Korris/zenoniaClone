using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Warrior sword layer of the Astral Kin test hero (14/12/2026, Tools/build-astral-kin-sword.py, json `sword`). ChatGPT (이은창) designed
    /// the sword and the holding pose (Spec V1.1 / V1.2): right hand always; screen angle grip -> tip per direction and walk frame; DOWN /
    /// RIGHT the sword is in FRONT of the body with the fingers (the body's own fist pixels, hand sheet) drawn over the grip; UP / LEFT it
    /// is BEHIND the body, which covers the grip. Never mirrored. Same sprite and size for idle and walk and for every race; the idle-down
    /// figure uses its race's fist point + finger overlay.
    /// </summary>
    public sealed partial class AstralKinWalkFigure
    {
        [Serializable] class SwordDir { public string dir, handSheet; public bool front; public float idleAngle; public float[] angles, hands; }
        [Serializable] class SwordIdle { public string race, handOverlay; public float[] hand; public float angle; }
        [Serializable] class SwordData { public string sprite; public float[] pivot; public SwordDir[] dirs; public SwordIdle[] idle; }

        Sprite swordSprite;
        readonly SwordDir[] swordDirs = new SwordDir[4];
        readonly Sprite[][] fingers = new Sprite[4][];
        SwordIdle swordIdle;
        Sprite idleFingers;
        SpriteRenderer sword, hand;

        void LoadSword(string race)
        {
            SwordData s = data.sword;
            if (s == null || s.dirs == null || s.pivot == null) return;
            Texture2D t = Resources.Load<Texture2D>(s.sprite);
            if (t == null) return;
            swordSprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(s.pivot[0] / t.width, 1f - s.pivot[1] / t.height), ppu);
            foreach (SwordDir sd in s.dirs)
            {
                int i = Array.IndexOf(DirOrder, sd.dir);
                if (i < 0) continue;
                swordDirs[i] = sd;
                Texture2D hs = string.IsNullOrEmpty(sd.handSheet) ? null : Resources.Load<Texture2D>(sd.handSheet);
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
            Texture2D t = swordIdle == null ? null : Resources.Load<Texture2D>(swordIdle.handOverlay);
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
            bool ok = sd != null && !dead && (!standingDown || swordIdle != null);
            sword.enabled = ok;
            hand.enabled = false;
            if (!ok) return;
            float[] p = standingDown ? swordIdle.hand : new[] { sd.hands[2 * f], sd.hands[2 * f + 1] };
            float angle = standingDown ? swordIdle.angle : moving ? sd.angles[f] : sd.idleAngle;
            sword.transform.localPosition = Local(p);
            sword.transform.localRotation = Quaternion.Euler(0f, 0f, -angle); // screen degrees clockwise from up -> Unity z counter-clockwise
            sword.sortingOrder = sd.front ? order + 5 : order + 3;
            Sprite fingersNow = standingDown ? idleFingers : fingers[d] != null ? fingers[d][f] : null;
            if (sd.front && fingersNow != null)
            {
                hand.sprite = fingersNow;
                hand.transform.localPosition = Vector3.zero;
                hand.sortingOrder = order + 6;
                hand.enabled = true;
            }
        }
    }
}
