using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Test flag `--astral-buddy mechanic-rabbit` (22/12/2026, user: "cho con mechanic thỏ đứng yên đi tui sẽ điều khiển battle mage"):
    /// a second Astral Kin hero stands still in its idle-down frame beside the spot where the hero first appears, so two drawing styles
    /// can be compared side by side in game. Drawn with the same figure code and material as the playing hero (ink outline included).
    /// Comma list (`--astral-buddy cat-light,cat-dark,mechanic-rabbit`): the figures stand 30, 60, 90 ... units to the right, in order;
    /// cat-light / cat-dark = still cats from the ChatGPT compare sheets (AstralCatCompareStill).
    /// </summary>
    public sealed class AstralKinBuddy : MonoBehaviour
    {
        const float SideUnits = 30f; // gap between figures, first one to the right of the hero's first spot
        string[] figures;
        Transform built;
        string builtMap;

        /// <summary>Adds the buddies when `--astral-buddy <figure[,figure...]>` is on the command line (not in a release build).</summary>
        public static void AttachIfRequested(GameObject root)
        {
            string[] a = Bootstrap.LaunchArgs ?? Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "--astral-buddy");
            if (i < 0 || i + 1 >= a.Length || ReleaseBuild.IsRelease) return;
            var buddy = root.AddComponent<AstralKinBuddy>();
            buddy.figures = a[i + 1].ToLowerInvariant().Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            // `--astral-buddy-dx -30`: gap / side (negative = to the left), e.g. when a rock on Sunshore hides the legs on the right
            int j = Array.IndexOf(a, "--astral-buddy-dx");
            if (j >= 0 && j + 1 < a.Length && float.TryParse(a[j + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float dx))
                buddy.gap = dx;
            j = Array.IndexOf(a, "--astral-buddy-dy"); // `--astral-buddy-dy 15`: the row stands 15 units up (behind / above the hero's spot)
            if (j >= 0 && j + 1 < a.Length && float.TryParse(a[j + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float dy))
                buddy.rise = dy;
            j = Array.IndexOf(a, "--astral-buddy-x0"); // `--astral-buddy-x0 -40`: first figure's x offset from the hero (default = the gap)
            if (j >= 0 && j + 1 < a.Length && float.TryParse(a[j + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x0))
                buddy.start = x0;
        }

        float rise;
        float? start;

        float gap = SideUnits;

        void Update()
        {
            HeroController me = GameSession.Hero;
            IGameMap map = MapRegistry.Current;
            string id = map != null ? map.Id : null;
            if (built != null && id != builtMap) { Destroy(built.gameObject); built = null; }
            if (built != null || me == null || id == null) return;
            builtMap = id;
            built = new GameObject("AstralKinBuddies").transform;
            float ppu = 19.35f / Mathf.Max(0.1f, DevStartConfig.HeroScale()); // AstralKinDemo's figure ppu (lineup.json ppu when present)
            TextAsset ta = Resources.Load<TextAsset>("Data/astral-kin/lineup");
            if (ta != null && ta.text.Contains("\"ppu\""))
            {
                var m = System.Text.RegularExpressions.Regex.Match(ta.text, "\"ppu\"\\s*:\\s*([0-9.]+)");
                if (m.Success) ppu = float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) / Mathf.Max(0.1f, DevStartConfig.HeroScale());
            }
            for (int n = 0; n < figures.Length; n++) Place(figures[n].Trim(), me.Position + new Vector2((start ?? gap) + gap * n, rise), ppu);
        }

        /// <summary>Any other figure: its whole still Sprites/astral-kin/&lt;figure&gt;.png (warrior-lion, assassin-wolf, cleric-deer,
        /// archer-fox ...), feet at the bottom centre, at the lineup ppu like the `--astral-lineup` demo.</summary>
        static bool ShowFigureStill(SpriteRenderer body, float ppu, string figure)
        {
            if (figure == "archer-fox") // the fox in game is archer-fox-actions (archer-fox.png is an older still): idle-down cell, AstralFoxArcher pose 0
            {
                Texture2D sheet = Resources.Load<Texture2D>("Sprites/astral-kin/archer-fox-actions");
                if (sheet == null) return false;
                float k = sheet.width / 1254f, x0 = 37, y0 = 0, w = 276 - 37, h = 303;
                var r = new Rect(x0 * k, sheet.height - (y0 + h) * k, w * k, h * k);
                body.sprite = Sprite.Create(sheet, r, new Vector2((172 - x0) / w, (y0 + h - 297) / h), ppu * k * 293f / 401f, 0, SpriteMeshType.FullRect);
                return true;
            }
            Texture2D tex = Resources.Load<Texture2D>("Sprites/astral-kin/" + figure);
            if (tex == null) return false;
            if (figure == "cleric-deer") // a 4x4 pose sheet, not a still: idle-down cell, same frame / pivot / scale as AstralDeerCleric pose 0
            {
                var rect = new Rect(50, tex.height - 309, 224, 309);
                body.sprite = Sprite.Create(tex, rect, new Vector2((159 - 50) / rect.width, (309 - 294) / rect.height), ppu / 1.51f, 0, SpriteMeshType.FullRect);
                return true;
            }
            body.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), ppu);
            return true;
        }

        void Place(string figure, Vector2 feet, float ppu)
        {
            Transform t = new GameObject("AstralKinBuddy_" + figure).transform;
            t.SetParent(built, false);
            t.position = new Vector3(feet.x, feet.y, 0f);
            int order = GameConfig.OrderBase(feet.y);
            SpriteRenderer shadow = ProceduralSprites.Child(t, "Shadow", ProceduralSprites.Shadow());
            shadow.transform.localScale = new Vector3(10f, 10f, 1f);
            shadow.color = new Color(0f, 0f, 0f, 0.3f);
            shadow.sortingOrder = order;
            var body = new GameObject("Body").AddComponent<SpriteRenderer>();
            body.transform.SetParent(t, false);
            body.sortingOrder = order + 3;
            bool ok = false;
            if (figure == "mechanic-rabbit")
            {
                AstralRabbitMechanic rabbit = AstralRabbitMechanic.Create(body, ppu);
                if (rabbit != null) { rabbit.ShowStill(); ok = true; }
            }
            else ok = AstralCatCompareStill.Show(body, ppu, figure) || ShowFigureStill(body, ppu, figure);
            if (ok) Debug.Log("[ZenoniaProto] --astral-buddy: " + figure + " stands at " + feet);
            else Debug.LogWarning("[ZenoniaProto] --astral-buddy: unknown or missing figure " + figure);
        }
    }
}
