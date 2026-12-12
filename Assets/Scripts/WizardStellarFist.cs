using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// One falling fist of Stellar Zero (Battlemage skill 8; 3 of them since 09/12, user: "rơi 3 lần và lần cuối nhìn lực nhất", "chưa kịp thấy cú đấm").
    /// Timeline in `fx` ms: appears high at Appear and HANGS while its glow builds (charge), falls speeding up from Fall, lands on `at` at Land (= the
    /// Strike AtMs of SkillTable), stays squashed on the ground for HoldMs, then fades. The fist is a SOLID summoned object, so it is the ChatGPT-painted
    /// "Stellar Puff" gauntlet (docs/sprite-rules.md exception; source Assets/ArtLibrary/classes/wizard/fx/stellar-zero-fist-src.png) over a soft cyan
    /// halo, with an additive #70DFFF rim of its own outline and the shader descent trail. Missing image: the old flat mask quads.
    /// </summary>
    public sealed class WizardStellarFist : MonoBehaviour
    {
        /// <summary>Timing and size of one fist (ms on the FX clock, sizes in H).</summary>
        public struct Plan
        {
            public float Appear, Fall, Land, HoldMs, SizeH, StartH;
            public Plan(float appear, float fall, float land, float holdMs, float sizeH, float startH)
            {
                Appear = appear; Fall = fall; Land = land; HoldMs = holdMs; SizeH = sizeH; StartH = startH;
            }
        }

        const string FistImage = "Sprites/classes/wizard/fx/stellar-zero/fist";
        const float FadeMs = 140f;
        // The painted fist leans (wrist up-right, knuckles down-left, as in the concept's IMPACT panel): it comes in on a matching slant from
        // DriftK x its size to the right, the trail along that line; the art is turned ArtTurn degrees so it leans a bit less.
        const float DriftK = 0.43f, ArtTurn = 10f;
        static readonly Color RimTint = new Color(0.44f, 0.87f, 1f);   // #70DFFF outer glow (ChatGPT review 09/12)
        static Sprite art;

        ClericLightFx fx;
        Plan p;
        Transform root, body;                       // root = the knuckles; body = the painted parts (squashed on landing)
        MeshRenderer trail, halo, rim, fist, star;  // rim / fist / star: fallback masks only
        SpriteRenderer painted, glow;
        Vector2 at;
        float drift, slant, startH = -1f;          // startH: StartH lowered so the hanging fist stays on screen (set on the first shown frame)

        public static void Launch(ClericLightFx fx, Vector2 at, Plan plan)
        {
            var s = fx.gameObject.AddComponent<WizardStellarFist>();
            s.fx = fx; s.at = at; s.p = plan;
            float H = BattlemageLook.H, size = plan.SizeH * H;
            s.drift = DriftK * size;
            s.slant = Mathf.Atan2(s.drift, plan.StartH * H);
            s.root = new GameObject("BmStellarFist").transform;
            s.root.SetParent(fx.transform, false);
            int o = FeelConfig.FxOrder;
            s.trail = Part(s.root, "Trail", BattlemageLook.M(ClericLightLook.Streak, BattlemageLook.Cryo, ClericLightLook.Role.Glyph), 0.6f * size, 1.2f * size, Vector2.zero, o - 4);
            Sprite pic = Art();
            if (pic != null)
            {
                s.halo = Part(s.root, "Halo", BattlemageLook.Flash(BattlemageLook.Cryo), 1.45f * size, 1.45f * size, new Vector2(0f, 0.5f * size), o - 5);
                s.body = new GameObject("Body").transform;
                s.body.SetParent(s.root, false);
                s.body.localRotation = Quaternion.Euler(0f, 0f, ArtTurn);
                s.glow = MakeSprite(s.body, "Glow", pic, FeelMaterials.Additive, o - 3);
                s.glow.transform.localScale = new Vector3(1.07f, 1.05f, 1f);   // a cyan rim of the fist's own outline (~5 % of its width)
                s.painted = MakeSprite(s.body, "Fist", pic, FeelMaterials.SpriteFlash, o - 2);
                s.trail.transform.localPosition = new Vector3(Mathf.Sin(s.slant), Mathf.Cos(s.slant), 0f) * 1.15f * size; // above the wrist
                s.trail.transform.localRotation = Quaternion.Euler(0f, 0f, -s.slant * Mathf.Rad2Deg);
            }
            else
            {
                Debug.LogWarning("[ZenoniaProto] Missing Resources/" + FistImage + ".png, Stellar Zero uses the mask fist.");
                s.drift = 0f;
                s.trail.transform.localPosition = new Vector3(0f, 1.15f * size, 0f);
                s.rim = Part(s.root, "Rim", BattlemageLook.Glyph(BattlemageLook.Fist, BattlemageLook.Star), 1.12f * size, 1.12f * size, new Vector2(0f, 0.4f * size), o - 3);
                s.fist = Part(s.root, "Fist", BattlemageLook.Glyph(BattlemageLook.Fist, BattlemageLook.Cryo), size, size, new Vector2(0f, 0.4f * size), o - 2);
                s.star = Part(s.root, "Star", BattlemageLook.Glyph(BattlemageLook.Star5, BattlemageLook.Cryo), 0.47f * size, 0.47f * size, new Vector2(0f, 0.37f * size), o - 1);
                s.rim.transform.localRotation = s.fist.transform.localRotation = Quaternion.Euler(0f, 0f, 180f); // knuckles down
            }
            s.root.gameObject.SetActive(false);
        }

        /// <summary>The painted fist (a plain texture like its neighbours, so no sprite import settings are needed), cached; null when missing.</summary>
        static Sprite Art()
        {
            if (art != null) return art;
            Texture2D t = Resources.Load<Texture2D>(FistImage);
            if (t == null) return null;
            t.wrapMode = TextureWrapMode.Clamp;
            art = Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            art.name = "StellarZeroFist";
            return art;
        }

        static MeshRenderer Part(Transform root, string name, Material m, float w, float h, Vector2 off, int order)
        {
            MeshRenderer r = LightSkillAssets.Quad(root, name, m, false, order);
            r.transform.localScale = new Vector3(w, h, 1f);
            r.transform.localPosition = new Vector3(off.x, off.y, 0f);
            return r;
        }

        static SpriteRenderer MakeSprite(Transform parent, string name, Sprite pic, Material m, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = pic;
            r.sharedMaterial = m;
            r.sortingOrder = order;
            return r;
        }

        Vector3 PointAt(float x, float up)
        {
            return ClericLightFx.Deep ? ClericLightFx.PicturePoint(at, new Vector2(x, up)) : new Vector3(at.x + x, at.y + up, 0f);
        }

        /// <summary>
        /// The highest start height up to `want` at which the whole hanging fist (its top ~1.05 x its size over the knuckles) is under 94 % of the
        /// screen height, never below 1.5 H so the fall still reads (09/12: aimed far up the screen, the charge hung cut off by the top edge).
        /// </summary>
        float FitOnScreen(float want, float size)
        {
            Camera cam = Camera.main;
            float H = BattlemageLook.H;
            if (cam == null) return want;
            for (float h = want; h > 1.5f * H; h -= 0.1f * H)
                if (cam.WorldToViewportPoint(PointAt(drift, h + 1.05f * size)).y <= 0.94f) return h;
            return 1.5f * H;
        }

        void Update()
        {
            float age = fx.AgeMs, end = p.Land + p.HoldMs + FadeMs;
            bool on = age >= p.Appear && age < end && FeelConfig.FxOn;
            root.gameObject.SetActive(on);
            if (!on) return;
            float H = BattlemageLook.H, size = p.SizeH * H;
            float appear = Mathf.Clamp01((age - p.Appear) / 160f);                       // pops in
            float charge = Mathf.Clamp01((age - p.Appear) / Mathf.Max(1f, p.Fall - p.Appear)); // glow builds while it hangs
            float fall = Mathf.Clamp01((age - p.Fall) / Mathf.Max(1f, p.Land - p.Fall)), ease = fall * fall * fall; // ease-in cubic (spec: tăng tốc về cuối)
            float landed = age > p.Land ? age - p.Land : -1f;
            float fade = age > p.Land + p.HoldMs ? 1f - (age - p.Land - p.HoldMs) / FadeMs : 1f;
            float k = fx.Own ? 1f : 0.65f;
            float bob = age < p.Fall ? Mathf.Sin((age - p.Appear) * 0.012f) * 0.06f * H : 0f;   // hover while charging
            if (startH < 0f) startH = FitOnScreen(p.StartH * H, size);
            float height = Mathf.Lerp(startH, 0.04f * H, ease) + bob, x = Mathf.Lerp(drift, 0f, ease);
            root.position = PointAt(x, height);
            root.rotation = ClericLightFx.Deep ? View25D.Tilt : Quaternion.identity;
            root.localScale = new Vector3(1f, ClericLightFx.Deep ? ClericLightFx.PictureRise : 1f, 1f) * (0.55f + 0.45f * appear);
            LightSkillAssets.Set(trail, 0.9f * k * Mathf.Clamp01(fall * 3f) * (landed >= 0f ? Mathf.Clamp01(1f - landed / 120f) : 1f));
            if (painted == null)
            {
                float a0 = 0.95f * k * appear * fade;
                LightSkillAssets.Set(rim, a0); LightSkillAssets.Set(fist, a0); LightSkillAssets.Set(star, a0 / 0.95f);
                star.transform.localRotation = Quaternion.Euler(0f, 0f, age * 0.2f);
                return;
            }
            // Landing: slam squash (fast in, eases back to a slight squash) with the knuckles kept on the ground (the body pivot is the art's
            // centre, lifted so its bottom sits on the root); stays on the ground for HoldMs, then fades.
            float sq = landed < 0f ? 0f : landed < 70f ? Mathf.Sin(landed / 70f * Mathf.PI * 0.5f) : Mathf.Lerp(1f, 0.35f, Mathf.Clamp01((landed - 70f) / 160f));
            float sy = 1f - 0.2f * sq, bk = size / Mathf.Max(0.01f, painted.sprite.bounds.size.y);
            body.localPosition = new Vector3(0f, 0.48f * size * sy, 0f);
            body.localScale = new Vector3(bk * (1f + 0.12f * sq), bk * sy, 1f);
            float a = k * appear * fade;
            painted.color = new Color(1f, 1f, 1f, a);
            float flash = landed >= 0f ? 0.55f * Mathf.Clamp01(1f - landed / 90f) : 0.06f + 0.14f * charge * charge; // charge warms it up, contact flashes white
            FeelMaterials.SetFlash(painted, flash, 0.6f);
            float pulse = 0.8f + 0.2f * Mathf.Sin(age * 0.03f);
            glow.color = RimTint * (a * pulse * (0.45f + 0.55f * charge));
            LightSkillAssets.Set(halo, k * appear * fade * (0.25f + 0.4f * charge));
        }
    }
}
