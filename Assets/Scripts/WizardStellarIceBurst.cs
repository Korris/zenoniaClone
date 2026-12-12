using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Stellar Zero's contact burst (ChatGPT review 09/12, P1: "the last fist lacks an impact point right under the knuckles"): a ChatGPT-painted
    /// 6-frame flat ice fan (Resources Sprites/classes/wizard/fx/stellar-zero/ice-burst.png, one horizontal strip; source
    /// Assets/ArtLibrary/classes/wizard/fx/stellar-zero-iceburst-src.png) played over 180 ms from the landing, its white-cyan core 0.2 H in front of
    /// the knuckles, in front of the fist. The VFX rule of 09/12 (sprite + trail + particle) allows painted flipbooks for the IMPACT step.
    /// </summary>
    public sealed class WizardStellarIceBurst : MonoBehaviour
    {
        const string Strip = "Sprites/classes/wizard/fx/stellar-zero/ice-burst";
        const int Frames = 6;
        const float FrameMs = 30f, CorePivotY = 0.41f;   // core of the fan: 41 % up each frame (measured on the cut strip)
        static Sprite[] frames;

        ClericLightFx fx;
        Transform root;
        SpriteRenderer sr;
        Vector2 at;
        float t0, alpha, scale;

        /// <summary>Plays at `at` from `t0` ms on `fx`'s clock, `width` world units wide, peak `alpha`. No-op when the strip is missing.</summary>
        public static void Launch(ClericLightFx fx, Vector2 at, float t0, float width, float alpha)
        {
            Sprite[] f = Load();
            if (f == null) return;
            var s = fx.gameObject.AddComponent<WizardStellarIceBurst>();
            s.fx = fx; s.at = at; s.t0 = t0; s.alpha = alpha;
            s.root = new GameObject("BmStellarIceBurst").transform;
            s.root.SetParent(fx.transform, false);
            var go = new GameObject("Burst");
            go.transform.SetParent(s.root, false);
            s.sr = go.AddComponent<SpriteRenderer>();
            s.sr.sharedMaterial = FeelMaterials.SpriteFlash;
            s.sr.sortingOrder = FeelConfig.FxOrder + 1;
            s.scale = width / Mathf.Max(0.01f, f[0].bounds.size.x);
            s.root.gameObject.SetActive(false);
        }

        static Sprite[] Load()
        {
            if (frames != null) return frames;
            Texture2D t = Resources.Load<Texture2D>(Strip);
            if (t == null) { Debug.LogWarning("[ZenoniaProto] Missing Resources/" + Strip + ".png, Stellar Zero has no ice burst."); return null; }
            t.wrapMode = TextureWrapMode.Clamp;
            float w = t.width / (float)Frames;
            frames = new Sprite[Frames];
            for (int i = 0; i < Frames; i++)
                frames[i] = Sprite.Create(t, new Rect(i * w, 0f, w, t.height), new Vector2(0.5f, CorePivotY), 100f);
            return frames;
        }

        void Update()
        {
            float age = fx.AgeMs - t0;
            bool on = age >= 0f && age < Frames * FrameMs && FeelConfig.FxOn;
            root.gameObject.SetActive(on);
            if (!on) return;
            int i = Mathf.Clamp((int)(age / FrameMs), 0, Frames - 1);
            sr.sprite = frames[i];
            float H = BattlemageLook.H, k = fx.Own ? 1f : 0.65f;
            sr.color = new Color(1f, 1f, 1f, alpha * k * (i < 4 ? 1f : 0.8f));
            FeelMaterials.SetFlash(sr, i == 0 ? 0.35f : 0f, 0.4f);
            Vector2 front = new Vector2(0f, -0.2f * H);                       // just in front of the knuckles (toward the camera)
            root.position = ClericLightFx.Deep ? ClericLightFx.PicturePoint(at, front) : new Vector3(at.x + front.x, at.y + front.y, 0f);
            root.rotation = ClericLightFx.Deep ? View25D.Tilt : Quaternion.identity;
            root.localScale = new Vector3(scale, scale * 1.4f * (ClericLightFx.Deep ? ClericLightFx.PictureRise : 1f), 1f); // the painted fan is flatter than 2.5:1: Y x 1.4 (ChatGPT)
        }
    }
}
