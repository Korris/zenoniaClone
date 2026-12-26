using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// BM06 Rune Ward hybrid picture (plan pham tan bm-hybrid-plan-pham-tan.txt "BM06", visual weight 55 %), maintained every frame on the caster by
    /// BattlemageRuneWardFx.LateUpdate. Painted pieces (RGB untouched) + RuneWardSprite shader, S = shield start (SkillTable.BmWardShieldMs):
    ///  Khắc ấn   0 .. S      : 3 x T03 rune diamonds orbit the waist (fade in 120 ms), pulled in and gone over S .. S+150.
    ///  Kích hoạt S .. S+150  : T01 shell scale 70 % -> 105 % (0-90 ms) -> 100 % (150 ms), alpha in over 90 ms, short glow at the pop.
    ///  Duy trì   S+150 ..    : T02 orbit ring turns slowly (40 deg / s, shader-rotated, back half behind the hero, front half over), shell breathes
    ///                          +-1.5 % and a soft shimmer slides over the face (face alpha 0.12-0.22, rim / facets / stars 0.75-0.95: the shader).
    ///  Chặn đòn  hit + 0..25 : T04 flash on the shell edge at the impact side, hit + 25..450 T05 crack there (rise 35 ms, fade from 150 ms).
    ///  Kết thúc  end + 0..300: shell erodes top-down (shader dissolve) + swells 8 %, orbit fades in 200 ms. A broken shield ends the picture at once.
    /// The rebound ring and shards are BattlemageRuneWardRebound (at the pulse). Everything hangs under the cast host, so it dies with it.
    /// The shell stays BEHIND the body (never a veil over the face); hits sit on the side rim.
    /// </summary>
    sealed class BattlemageRuneWardPainted
    {
        const int Slots = 4;
        const float HitFlashMs = 25f, HitCrackFrom = 25f, HitCrackMs = 450f;
        static readonly int FloatShell = Shader.PropertyToID("_Shell"), FloatShimmer = Shader.PropertyToID("_Shimmer"), FloatGlow = Shader.PropertyToID("_Glow"),
            FloatDissolve = Shader.PropertyToID("_Dissolve"), FloatRing = Shader.PropertyToID("_Ring"), FloatSpin = Shader.PropertyToID("_Spin"),
            FloatHalf = Shader.PropertyToID("_Half"), TexId = Shader.PropertyToID("_MainTex");

        readonly SpriteRenderer shell, orbitBack, orbitFront;
        readonly SpriteRenderer[] runes = new SpriteRenderer[3], flashes = new SpriteRenderer[Slots], cracks = new SpriteRenderer[Slots];
        readonly float[] hitAt = new float[Slots], hitAng = new float[Slots], hitRot = new float[Slots];
        readonly MaterialPropertyBlock blk = new MaterialPropertyBlock();
        readonly float k;
        int nextSlot;

        static float H { get { return BattlemageLook.H; } }

        // 23/12 user: "runeward cho bao quanh nguyên con người đi". H (20.5) is the body only, the cat is ~38 units incl. ears, so the old 1.75 H = 36 unit
        // shell was narrower than the hero is tall. Sizes now in hero heights: shell sphere (the painting fills its texture, 620x595) 1.45 x = 55 units
        // across, centred on the body centre 0.48 x = 18 above the feet; orbit ring 1.55 x wide at the waist 0.40 x; rim (hits) radius 0.70 x.
        public const float HeroH = 38f, ShellD = 1.45f * HeroH, ShellMidY = 0.48f * HeroH, OrbitD = 1.55f * HeroH, OrbitY = 0.40f * HeroH, RimR = 0.70f * HeroH;

        /// <param name="k">crowd LOD alpha scale (1 = own cast)</param>
        public BattlemageRuneWardPainted(Transform parent, float k)
        {
            this.k = k;
            shell = BattlemageRuneWardArt.Make(parent, "WardShell", BattlemageRuneWardArt.Shell);
            orbitBack = BattlemageRuneWardArt.Make(parent, "WardOrbitBack", BattlemageRuneWardArt.Orbit);
            orbitFront = BattlemageRuneWardArt.Make(parent, "WardOrbitFront", BattlemageRuneWardArt.Orbit);
            for (int i = 0; i < 3; i++) runes[i] = BattlemageRuneWardArt.Make(parent, "WardRune" + i, BattlemageRuneWardArt.Rune);
            for (int i = 0; i < Slots; i++)
            {
                flashes[i] = BattlemageRuneWardArt.Make(parent, "WardHitFlash" + i, BattlemageRuneWardArt.Hit);
                cracks[i] = BattlemageRuneWardArt.Make(parent, "WardHitCrack" + i, BattlemageRuneWardArt.Crack);
                hitAt[i] = -1e6f;
            }
        }

        /// <summary>A blocked hit at cast age `ageMs`. `dir` = screen direction of the blow seen from the hero (null = a random side:
        /// the shield soak has no direction hook yet), kept to the shell's side rim, never over the face.</summary>
        public void Hit(float ageMs, Vector2? dir = null)
        {
            int i = nextSlot; nextSlot = (nextSlot + 1) % Slots;
            float side = Random.value < 0.5f ? -1f : 1f, a;
            if (dir.HasValue && Mathf.Abs(dir.Value.x) > 0.2f) { side = Mathf.Sign(dir.Value.x); a = Mathf.Atan2(Mathf.Clamp(dir.Value.y, -0.7f, 0.9f), Mathf.Abs(dir.Value.x)); }
            else a = Random.Range(-35f, 55f) * Mathf.Deg2Rad;
            hitAt[i] = ageMs; hitAng[i] = a; hitRot[i] = Random.Range(0f, 360f);
            if (side < 0f) hitAng[i] = Mathf.PI - a;
        }

        /// <summary>Places everything round `feet` at cast age `age` (ms). shieldAt = age the shield started (-1 = not yet); endAt = age it ended
        /// (-1 = running); released = ended by time out / break (false = replaced by a recast: vanish at once).</summary>
        public void Lay(Vector2 feet, float age, float shieldAt, float endAt, bool released)
        {
            bool deep = ClericLightFx.Deep, fxOn = FeelConfig.FxOn, ended = endAt >= 0f;
            int back = GameConfig.OrderBase(feet.y) - 3, front = back + 12;
            Quaternion tilt = deep ? View25D.Tilt : Quaternion.identity;
            float since = shieldAt >= 0f ? age - shieldAt : -1f;                 // ms since the shield started
            float q = !ended ? 0f : released ? Mathf.Clamp01((age - endAt) / 300f) : 1f; // end progress: erodes over 300 ms

            LayRunes(feet, age, since, ended, back, front, tilt, deep, fxOn);

            // shell: pop 70 -> 105 % (0-90 ms) -> 100 % (150 ms), then breathes; on the end it swells 8 % and erodes
            bool shellOn = fxOn && since >= 0f && q < 1f;
            float pop = since < 90f ? Mathf.Lerp(0.70f, 1.05f, Smooth(since / 90f)) : Mathf.Lerp(1.05f, 1f, Smooth((since - 90f) / 60f));
            float scale = pop * (1f + 0.015f * Mathf.Sin(age * 0.004f)) * (1f + 0.08f * q);
            float alpha = Mathf.Clamp01(since / 90f) * (1f - q * q * q) * k;
            float glow = Mathf.Max(0.5f * (1f - Mathf.Clamp01(since / 60f)), HitGlow(age));
            Vector2 mid = new Vector2(0f, ShellMidY);
            float w = ShellD * scale;
            Put(shell, feet, mid, deep, back, tilt, shellOn, w);
            if (shell.enabled) Set(shell, alpha, FloatShell, 1f, FloatShimmer, age * 0.004f, FloatGlow, glow, FloatDissolve, q);

            // orbit ring: turns 40 deg / s about the waist; art is already squashed, so size it by width and re-squash to the view (flat 0.7, deep round)
            bool orbitOn = fxOn && since >= 0f && !(ended && (!released || age - endAt > 200f));
            float oa = Mathf.Clamp01(since / 90f) * (ended ? 1f - Mathf.Clamp01((age - endAt) / 200f) : 1f) * k * 0.95f;
            float ow = OrbitD * Mathf.Min(pop, 1.02f), oh = ow * (deep ? 1f : ClericLightFx.Squash);
            Vector3 ground = deep ? new Vector3(feet.x, feet.y, 0f) + View25D.Tilt * new Vector3(0f, OrbitY * ClericLightFx.PictureRise, 0f) : new Vector3(feet.x, feet.y + OrbitY, 0f);
            PlaceGround(orbitBack, ground, back + 1, orbitOn, ow, oh);
            PlaceGround(orbitFront, ground, front, orbitOn, ow, oh);
            if (orbitBack.enabled)
            {
                float spin = age * 0.0007f;
                Set(orbitBack, oa, FloatRing, 1f, FloatSpin, spin, FloatHalf, 1f);
                Set(orbitFront, oa, FloatRing, 1f, FloatSpin, spin, FloatHalf, -1f);
            }
            LayHits(feet, age, front, tilt, deep, fxOn, shellOn);
        }

        /// <summary>Khắc ấn: three T03 diamonds orbit the waist (300 deg / s), far side behind the body; pulled in over the shield pop.</summary>
        void LayRunes(Vector2 feet, float age, float since, bool ended, int back, int front, Quaternion tilt, bool deep, bool fxOn)
        {
            float v = Mathf.Clamp01(age / 120f), r = 1f;
            if (since >= 0f) { float u = Mathf.Clamp01(since / 150f); v *= 1f - u; r = 1f - 0.6f * u; }
            else if (ended) v = 0f;
            bool on = fxOn && v > 0.001f;
            for (int i = 0; i < 3; i++)
            {
                float a = (age * 0.3f + i * 120f) * Mathf.Deg2Rad;
                Vector2 off = new Vector2(Mathf.Cos(a) * 0.62f * HeroH * r, OrbitY + Mathf.Sin(a) * 0.2f * HeroH * r + Mathf.Sin(age * 0.008f + i * 2f) * 0.04f * HeroH);
                float w = 0.13f * HeroH * Mathf.Lerp(0.6f, 1f, v);
                Put(runes[i], feet, off, deep, Mathf.Sin(a) > 0f ? back - 1 : front, tilt * Quaternion.Euler(0f, 0f, Mathf.Sin(age * 0.006f + i) * 12f), on, w);
                if (runes[i].enabled) Set(runes[i], v * k * 0.95f);
            }
        }

        /// <summary>T04 flash (0..25 ms full, gone by 120) + T05 crack (rises 25..60, fades 150..450 ms) at the impact point on the shell rim.</summary>
        void LayHits(Vector2 feet, float age, int front, Quaternion tilt, bool deep, bool fxOn, bool shellOn)
        {
            for (int i = 0; i < Slots; i++)
            {
                float t = age - hitAt[i];
                bool fOn = fxOn && shellOn && t >= 0f && t < 130f, cOn = fxOn && shellOn && t >= HitCrackFrom && t < HitCrackMs;
                Vector2 off = new Vector2(0f, ShellMidY) + new Vector2(Mathf.Cos(hitAng[i]), Mathf.Sin(hitAng[i])) * RimR;
                float fa = t < HitFlashMs ? 1f : 1f - Mathf.Clamp01((t - HitFlashMs) / 95f), fw = 0.3f * HeroH * Mathf.Lerp(0.8f, 1.1f, Mathf.Clamp01(t / 60f));
                Put(flashes[i], feet, off, deep, front + 2, tilt * Quaternion.Euler(0f, 0f, hitRot[i]), fOn, fw);
                if (flashes[i].enabled) Set(flashes[i], fa * k, FloatGlow, 0.6f * fa);
                float ca = Mathf.Clamp01((t - HitCrackFrom) / 35f) * (1f - Mathf.Clamp01((t - 150f) / (HitCrackMs - 150f))) * 0.9f, cw = 0.32f * HeroH;
                Put(cracks[i], feet, off, deep, front + 1, tilt * Quaternion.Euler(0f, 0f, hitRot[i] * 0.3f), cOn, cw);
                if (cracks[i].enabled) Set(cracks[i], ca * k);
            }
        }

        /// <summary>Extra shell glow for ~120 ms after any recent hit (the shell brightens when it takes a blow).</summary>
        float HitGlow(float age)
        {
            float g = 0f;
            for (int i = 0; i < Slots; i++) g = Mathf.Max(g, 0.35f * (1f - Mathf.Clamp01((age - hitAt[i]) / 120f)) * (age >= hitAt[i] ? 1f : 0f));
            return g;
        }

        /// <summary>Upright billboard piece at picture offset `off`: width `w` units (sprites are 1 unit wide at scale 1, so the art's own
        /// aspect is kept), rotation `rot`. A piece whose PNG is missing stays hidden.</summary>
        static void Put(SpriteRenderer r, Vector2 feet, Vector2 off, bool deep, int order, Quaternion rot, bool on, float w)
        {
            r.enabled = on && r.sprite != null;
            if (!r.enabled) return;
            r.transform.position = deep ? ClericLightFx.PicturePoint(feet, off) : new Vector3(feet.x + off.x, feet.y + off.y, 0f);
            r.transform.rotation = rot;
            r.transform.localScale = new Vector3(w, w, 1f);
            r.sortingOrder = order;
        }

        /// <summary>Flat-on-the-ground piece (identity rotation; the view squash is already in `h`).</summary>
        static void PlaceGround(SpriteRenderer r, Vector3 pos, int order, bool on, float w, float h)
        {
            r.enabled = on && r.sprite != null;
            if (!r.enabled) return;
            r.transform.position = pos;
            r.transform.rotation = Quaternion.identity;
            r.transform.localScale = new Vector3(w, h / (r.sprite.rect.height / r.sprite.rect.width), 1f);
            r.sortingOrder = order;
        }

        /// <summary>Alpha via the vertex colour, numeric shader values via the property block (pairs: id, value).</summary>
        void Set(SpriteRenderer r, float alpha, int id1 = 0, float v1 = 0f, int id2 = 0, float v2 = 0f, int id3 = 0, float v3 = 0f, int id4 = 0, float v4 = 0f)
        {
            r.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            r.GetPropertyBlock(blk);
            blk.SetTexture(TexId, r.sprite.texture);
            if (id1 != 0) blk.SetFloat(id1, v1);
            if (id2 != 0) blk.SetFloat(id2, v2);
            if (id3 != 0) blk.SetFloat(id3, v3);
            if (id4 != 0) blk.SetFloat(id4, v4);
            r.SetPropertyBlock(blk);
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    }
}
