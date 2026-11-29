using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// NameTags: the RO Soft HUD's world labels (02-hud.png). Villagers get an ivory name pill with an icon (hammer = the gear smiths,
    /// the service face = everyone else) under their feet (28/11, like the player names; the quest marks keep the space over the head);
    /// your own green name gets the gold emblem on its left and a small HP bar above it, both under your ring. IMGUI like the other tags; pills are drawn in three parts (caps keep their round shape, the middle stretches), so
    /// the ChatGPT pill art never squashes.
    /// </summary>
    public partial class NameTags
    {
        const float TopBand = 96f, PillPadX = 12f, PillGap = 4f; // pill box model in canvas units
        GUIStyle pillText;

        // RO HUD pieces over the world (chat panel, Wanted banners, boss bar, toasts): IMGUI draws over every uGUI canvas, so a tag
        // whose rect touches one of them while it shows is skipped (user 19/11: names were printed over the chat and the bounty panel).
        static readonly System.Collections.Generic.List<RectTransform> occluders = new System.Collections.Generic.List<RectTransform>();
        static readonly Vector3[] occCorners = new Vector3[4];

        /// <summary>Keeps the name tags off `rt` whenever it is shown (overlay canvas).</summary>
        public static void Occlude(RectTransform rt) { if (rt != null && !occluders.Contains(rt)) occluders.Add(rt); }

        /// <summary>`r` (GUI space, y down) touches a shown occluder.</summary>
        static bool Occluded(Rect r)
        {
            for (int i = occluders.Count - 1; i >= 0; i--)
            {
                RectTransform o = occluders[i];
                if (o == null) { occluders.RemoveAt(i); continue; }
                if (!o.gameObject.activeInHierarchy) continue;
                CanvasGroup g = o.GetComponent<CanvasGroup>();
                if (g != null && g.alpha < 0.05f) continue;
                o.GetWorldCorners(occCorners); // screen pixels, y up
                if (Rect.MinMaxRect(occCorners[0].x, Screen.height - occCorners[2].y, occCorners[2].x, Screen.height - occCorners[0].y).Overlaps(r)) return true;
            }
            return false;
        }

        /// <summary>`r` (GUI space, y down) sits under the RO HUD's top row (status / menu captions / minimap) or a shown RO panel:
        /// world labels (monster foot labels) hide there like the IMGUI tags.</summary>
        public static bool CoversHud(Rect r)
        {
            if (RoHud.Active && r.y < Mathf.Max(TopBand, RoHudBossBar.Bottom + 8f) * (Screen.height / 640f)) return true;
            return Occluded(r);
        }

        static Texture2D Tex(string piece)
        {
            Sprite s = RoSoftSprites.Named(piece);
            return s != null ? s.texture : null;
        }

        /// <summary>A horizontal pill: left cap, stretched middle, right cap (cap = half the texture height, in texture pixels).</summary>
        static void Pill(Rect r, Texture2D tex)
        {
            if (tex == null) return;
            // Whole pixels, and the middle drawn first one pixel into each cap: IMGUI snaps fractional rects to pixels, and a 1 px gap at the
            // middle / cap seam showed the world through it as a thin vertical line inside the pill end (user 19/11, "2 dấu gạch ở 2 đầu").
            r = new Rect(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(r.width), Mathf.Round(r.height));
            float capU = tex.height * 0.5f / tex.width, capW = Mathf.Round(r.height * 0.5f), seam = 1f / tex.width;
            GUI.DrawTextureWithTexCoords(new Rect(r.x + capW - 1f, r.y, r.width - capW * 2f + 2f, r.height), tex, new Rect(capU - seam, 0f, 1f - capU * 2f + seam * 2f, 1f));
            GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, capW, r.height), tex, new Rect(0f, 0f, capU, 1f));
            GUI.DrawTextureWithTexCoords(new Rect(r.xMax - capW, r.y, capW, r.height), tex, new Rect(1f - capU, 0f, capU, 1f));
        }

        void DrawVillagerPills(Camera cam)
        {
            Texture2D pill = Tex("hud-name-pill");
            if (pill == null) return;
            float s = Screen.height / 640f;
            if (pillText == null) pillText = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, font = RoSoftTheme.Bold };
            pillText.fontSize = Mathf.Max(10, Mathf.RoundToInt(13f * s));
            pillText.normal.textColor = RoSoftTheme.Ink;
            float h = 22f * s, icon = 14f * s, pad = PillPadX * s, gap = PillGap * s;
            foreach (TownNpc n in TownNpc.Villagers)
            {
                if (n == null || n.Def == null) continue;
                Vector2 foot;
                if (!FootAnchor(cam, n.Feet, ShadowHalfW, ShadowHalfH, out foot) || foot.x < -100f || foot.x > Screen.width + 100f || foot.y < -40f || foot.y > Screen.height + 40f) continue;
                var label = new GUIContent(n.Def.Name);
                float tw = pillText.CalcSize(label).x, w = pad + icon + gap + tw + pad;
                var r = new Rect(foot.x - w * 0.5f, foot.y + FootGapPt * s, w, h);
                if (r.y < Mathf.Max(TopBand, RoHudBossBar.Bottom + 8f) * s) continue; // IMGUI draws over the HUD: no pill under the status / menu / minimap row
                if (Occluded(r)) continue; // nor over an RO panel / banner (Occlude)
                Pill(r, pill);
                Texture2D ic = Tex(GearShops.IsSeller(n.Def.Id) ? "hud-icon-hammer" : "hud-icon-service");
                if (ic != null) GUI.DrawTexture(new Rect(r.x + pad, r.y + (h - icon) * 0.5f, icon, icon), ic, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(r.x + pad + icon + gap, r.y, tw + 2f, h), label, pillText);
            }
        }

        // Own plate extras (RO HUD), placed under your feet by DrawOwnName; `k` scales them with the name size (13-point design).

        /// <summary>The gold emblem left of the name rect `name` (zero when the art is missing).</summary>
        static Rect EmblemRect(Rect name, float k)
        {
            if (Tex("hud-emblem") == null) return Rect.zero;
            float s = Screen.height / 640f * k, e = 23f * s;
            return new Rect(name.x - e - 2f * s, name.center.y - e * 0.5f, e, e);
        }

        /// <summary>The small HP bar centred on `x`, top at `top` (zero when the art is missing or the hero has no HP).</summary>
        static Rect OwnBarRect(float x, float top, HeroController me, float k)
        {
            if (Tex("hud-name-hp-track") == null || Tex("hud-name-hp-fill") == null || me.MaxHp <= 0f) return Rect.zero;
            float s = Screen.height / 640f * k, w = 88f * s, h = 8f * s;
            return new Rect(x - w * 0.5f, top, w, h);
        }

        static void DrawOwnBar(Rect r, HeroController me)
        {
            Pill(r, Tex("hud-name-hp-track"));
            float v = Mathf.Clamp01(me.Hp / me.MaxHp);
            if (v > 0f) Pill(new Rect(r.x + 1f, r.y + 1f, Mathf.Max(r.height, (r.width - 2f) * v), r.height - 2f), Tex("hud-name-hp-fill"));
        }
    }
}
