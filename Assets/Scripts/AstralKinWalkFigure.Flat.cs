using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Warrior lion R5 flat walk (24/12/2026, user: "ko thay đầu theo mỗi loài nữa, ghép như mechanic" + "sửa walk theo dáng đứng đó"): ChatGPT
    /// repainted each direction's 8-frame walk from the new idles as ONE picture (body + head + tail + sword), so while the Delete test
    /// (MechanicV4IdleTest.On) is on and the lion walks, the body renderer shows that cell and the separate head / tail / legs / sword / hand
    /// layers are hidden. Swing / skills / standing keep their own paths (standing = the V4 idle overlay).
    /// Sheets: Sprites/astral-kin/walk/flat/warrior-lion-walk-&lt;dir&gt;-r5 (Tools/build-warrior-lion-flat-walk.py walk), same 4x2 grid,
    /// cell size, feet and sole row as the body sheets.
    /// </summary>
    public sealed partial class AstralKinWalkFigure
    {
        Sprite[][] flatWalk;

        Sprite FlatWalk(int d, int f)
        {
            if (species != "lion") return null;
            if (flatWalk == null)
            {
                flatWalk = new Sprite[4][];
                for (int i = 0; i < 4; i++)
                {
                    var tex = Resources.Load<Texture2D>("Sprites/astral-kin/walk/flat/warrior-lion-walk-" + DirOrder[i] + "-r5");
                    if (tex == null) continue;
                    float k = tex.width / (data.cellW * 4f);
                    flatWalk[i] = new Sprite[8];
                    for (int n = 0; n < 8; n++)
                    {
                        var r = new Rect((n % 4) * data.cellW * k, tex.height - (n / 4 + 1) * data.cellH * k, data.cellW * k, data.cellH * k);
                        flatWalk[i][n] = Sprite.Create(tex, r, new Vector2(data.feetX / data.cellW, (data.cellH - data.soleRow) / data.cellH), ppu * k);
                    }
                }
            }
            Sprite[] set = flatWalk[d];
            return set == null ? null : set[Mathf.Clamp(f, 0, set.Length - 1)];
        }

        float flatStride;

        /// <summary>True when the flat walk cell was drawn (caller returns): one picture, every other layer off.
        /// Same cadence as the Mechanic rabbit (user 24/12: "sao cái dáng đi không tự nhiên như mechanic", AstralRabbitMechanic.Draw):
        /// a 0.56 s cycle of 4 beats (step, pass, other step, pass) from cells 0 / 2 / 4 / 6 of the 8 painted ones, plus a little hop on every
        /// step (|sin| lift), instead of running the 8 uneven ChatGPT cells back to back without any bounce.</summary>
        bool DrawFlatWalk(int d, int f, int order)
        {
            if (!MechanicV4IdleTest.On) return false;
            flatStride = Mathf.Repeat(flatStride + Time.deltaTime / .56f, 1);
            Sprite s = FlatWalk(d, (int)(flatStride * 4) * 2);
            if (s == null) return false;
            float lift = Mathf.Abs(Mathf.Sin(flatStride * 2 * Mathf.PI)) * .65f;
            body.sprite = s;
            body.enabled = true;
            body.flipX = false;
            body.transform.localPosition = new Vector3(0, lift, 0);
            body.transform.localRotation = Quaternion.identity;
            body.transform.localScale = Vector3.one;
            body.sortingOrder = order + 4;
            head.enabled = tail.enabled = legs.enabled = false;
            if (sword != null) sword.enabled = false;
            if (hand != null) hand.enabled = false;
            if (idleFront != null) idleFront.enabled = false;
            if (wasIdleMats) { RestoreIdleMaterials(); wasIdleMats = false; }
            wasIdle = false;
            return true;
        }
    }
}
