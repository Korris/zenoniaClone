using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The flying greatsword of BLADE CYCLONE V2 "Astral Blade Vortex" (ChatGPT Tan Pham, docs/reference/vfx-hybrid-recipe/blade-cyclone-redesign-chatgpt.md
    /// sections 2-4, 10): the hero's OWN equipped greatsword art (Sprites/classes/warrior/weapons/greatsword/greatsword-tN, any of the 10 tiers, original
    /// colours) leaves the hands at launch, orbits the hero on WarriorBladeCycloneOrbit (widening spiral to 0.85 R, 1.2 -> 2.9 turns / s, back home after
    /// the finisher) and drags 2-6 champagne AFTERIMAGES (copies of the same art recoloured champagne -> ivory, alpha 0.48 / 0.34 / 0.23 / 0.15 / 0.09 /
    /// 0.045, 28-34 ms apart, scale 1 -> 0.92). The real blade stays sharp (no blur); the ghosts carry the speed.
    ///  - blade: 1.05-1.15 H for T0, longer tiers by their art (damped); tip leads along the ring, turned 20 degrees outward; centre 0.55 H up +-0.08 H;
    ///  - 2.5D depth (section 10): the blade and each ghost sort IN FRONT of the hero on the near half of the ring, BEHIND him on the far half;
    ///  - the hero's held weapon is hidden while it flies (HeroRenderer.SkillHidesWeapon), restored at home / on destroy (death, map change);
    ///  - painted sword-light shards (BC-SHARDS atlas, HybridFxEmitter) peel off the blade along its tangent, drifting out and up.
    /// Lives under the cast's ClericLightFx host (same clock, crowd LOD, cleared on a map change).
    /// </summary>
    public sealed class WarriorBladeCycloneVortex : MonoBehaviour
    {
        // User 11/12 after playing V2 ("ko thấy dư ảnh"): 5 ghosts 50 ms apart (gone after 250 ms), strong start, champagne-tinted outlined art;
        // with the slower spin they sit ~25 degrees apart round the ring, each one readable (was 6 x 42 ms 0.78 .. 0.09, a merged chain)
        const int Ghosts = 5;
        static readonly float[] GhostAlpha = { 0.76f, 0.55f, 0.36f, 0.2f, 0.1f } /* r4 P1.1 */;
        const float GhostStepMs = 90f /* r3 P1.1: ~42 deg apart */, TiltOutDeg = 20f, HeightH = 0.55f, BobH = 0.08f;
        static float H { get { return WarriorLightLook.H; } }

        ClericLightFx host;
        HeroController hero;
        WarriorBladeCycloneOrbit orbit;
        SpriteRenderer blade;
        readonly SpriteRenderer[] ghosts = new SpriteRenderer[Ghosts];
        HybridFxEmitter shards;
        float shardDebt, launchMs, homeMs;
        bool hidden;

        /// <summary>Height (units) of the blade centre at `ms`: 0.55 H, bobbing +-0.08 H (the trails ride the same curve).</summary>
        public static float HeightAt(float ms) { return (HeightH + BobH * Mathf.Sin(ms * 0.0071f)) * H; }
        /// <summary>The tip's offset from the blade centre: units along the ring (ahead) and outward (tip turned TiltOutDeg out, 85 % of half the length).</summary>
        public float TipAlong { get; private set; }
        public float TipOut { get; private set; }

        /// <summary>Starts the flying blade of `hero` on `host` (null when the hero has no greatsword art: the caller keeps the light rings only).</summary>
        public static WarriorBladeCycloneVortex Start(ClericLightFx host, HeroController hero, WarriorBladeCycloneOrbit orbit, HybridFxEmitter shards)
        {
            if (host == null || hero == null || hero.View == null) return null;
            int tier = Mathf.Clamp(hero.View.WeaponArt, 0, 9);
            Texture2D tex = Resources.Load<Texture2D>("Sprites/classes/warrior/weapons/greatsword/greatsword-t" + tier);
            if (tex == null) return null;
            var go = new GameObject("CycloneBlade");
            go.transform.SetParent(host.transform, false);
            var v = go.AddComponent<WarriorBladeCycloneVortex>();
            v.host = host; v.hero = hero; v.orbit = orbit; v.shards = shards;
            v.launchMs = orbit.LaunchMs - 50f; v.homeMs = orbit.HomeMs;
            // the SAME size as the blade in his hands (user 11/12: "cây kiếm khi bay ra phải bằng kích thước đang cầm chứ"): art pixels x the held
            // weapon's world units per pixel (set Ppu, figure / crowd scale); 1.1 H x art length (damped) only without a layered set
            float wpp = hero.View.WeaponWorldPerPixel;
            float len = wpp > 0f ? tex.height * wpp : 1.1f * H * Mathf.Pow(tex.height / 422f, 0.6f);
            Sprite real = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.height / len);
            Sprite ghost = WarriorBladeCycloneGhostArt.For(tex, tier, len), thin = WarriorBladeCycloneGhostArt.For(tex, tier, len, 1);
            v.TipAlong = 0.425f * len * Mathf.Cos(TiltOutDeg * Mathf.Deg2Rad);
            v.TipOut = 0.425f * len * Mathf.Sin(TiltOutDeg * Mathf.Deg2Rad);
            v.blade = v.Part("Blade", real);
            for (int i = 0; i < Ghosts; i++) v.ghosts[i] = v.Part("Ghost" + i, (i >= 2 ? thin ?? ghost : ghost) ?? real); // ghosts 3-5: 1 px rim (r4 P1.1)
            return v;
        }

        /// <summary>A sprite under its own holder: the holder carries the ground-plane squash (flat view) so the child's turn lies FLAT on the ground.</summary>
        SpriteRenderer Part(string name, Sprite s)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(transform, false);
            var go = new GameObject("Art");
            go.transform.SetParent(holder.transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s;
            r.enabled = false;
            return r;
        }

        /// <summary>The blade lying flat at `ms` (user 11/12: "cho nó nằm ngang ra"): world position of its centre (ground point lifted `up`), its
        /// GROUND direction (deg, tip: the clockwise tangent turned TiltOutDeg outward) and whether it is on the far half of the ring.</summary>
        Vector3 Pose(float ms, Vector2 anchor, out float groundDeg, out bool far)
        {
            float rad = orbit.RadiusAt(ms), a = orbit.AngleAt(ms) * Mathf.Deg2Rad;
            float up = HeightAt(ms);
            Vector2 tangent = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)), outward = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            float k = TiltOutDeg * Mathf.Deg2Rad;
            Vector2 dir = tangent * Mathf.Cos(k) + outward * Mathf.Sin(k);
            far = ClericLightFx.Deep ? Vector2.Dot(outward, View25D.GroundForward) > 0f : outward.y > 0f;
            Vector2 g = ClericLightFx.GroundRing(a, rad);
            // user 11/12 after patch 2 ("không bằng kích thước hoặc góc độ, nhìn kì kì"): only the PATH lies on the ground; the art keeps the held
            // blade's exact size and is turned in SCREEN space toward the projected direction (no squash / shear of the sprite)
            groundDeg = ClericLightFx.Deep ? HybridFxAssets.ScreenAngle(anchor + g, dir) : Mathf.Atan2(dir.y * ClericLightFx.Squash, dir.x) * Mathf.Rad2Deg;
            if (!ClericLightFx.Deep) return new Vector3(anchor.x + g.x, anchor.y + g.y + up, 0f);
            return new Vector3(anchor.x + g.x, anchor.y + g.y, 0f) + View25D.Tilt * new Vector3(0f, up * ClericLightFx.PictureRise, 0f);
        }

        void LateUpdate()
        {
            if (host == null || hero == null) { Destroy(gameObject); return; }
            float ms = host.AgeMs;
            bool flying = ms >= launchMs && ms < homeMs && FeelConfig.FxOn && !hero.IsDead;
            if (flying && !hidden) AlignToHeldBlade(ms);
            SetHidden(flying);
            blade.enabled = flying;
            if (!flying) { foreach (SpriteRenderer g in ghosts) g.enabled = false; return; }
            Vector2 anchor = hero.Position;
            int heroOrder = GameConfig.OrderBase(anchor.y);
            float deg; bool far;
            Vector3 p = Pose(ms, anchor, out deg, out far);
            // review r2 P1.1: ghosts sort over the heavy trail of their half, the blade over its ghosts; far half behind the hero (base - 1)
            Place(blade, p, deg, 1f, far ? heroOrder - 1 : heroOrder + 11);
            blade.color = Color.white;

            // 3 ghosts at launch growing to 5 at the peak, fewer while it slows home
            float speed = orbit.SpeedAt(ms) / WarriorBladeCycloneOrbit.SpeedScale;  // ChatGPT's turns / s scale
            int shown = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(3f, Ghosts, Mathf.InverseLerp(1.2f, 2.6f, speed))), 2, Ghosts);
            if (ms > orbit.FinishMs) shown = Mathf.Min(shown, Mathf.RoundToInt(Mathf.Lerp(Ghosts, 0f, (ms - orbit.FinishMs) / Mathf.Max(1f, homeMs - 30f - orbit.FinishMs)))); /* r4 P2.2: gone by home - 30 */ // r3 P2: 5 -> 0 on the way home
            if (host.Lod != FxTier.Own) shown = Mathf.Min(shown, host.Lod == FxTier.Near ? 3 : 2);  // LOD
            for (int i = 0; i < Ghosts; i++)
            {
                float gm = ms - (i + 1) * GhostStepMs;
                bool on = i < shown && gm >= launchMs;
                ghosts[i].enabled = on;
                if (!on) continue;
                float gd; bool gfar;
                Vector3 gp = Pose(gm, anchor, out gd, out gfar);
                Place(ghosts[i], gp, gd, Mathf.Lerp(1f, 0.92f, i / (Ghosts - 1f)), gfar ? heroOrder - 3 : heroOrder + 7); /* r3 P1.2: over the heavy trail, under the edge */   // hero layers use base .. base + 7
                ghosts[i].color = new Color(1f, 1f, 1f, GhostAlpha[i] * (host.Lod == FxTier.Own ? 1f : 0.7f));
            }
            EmitShards(ms, p, deg, speed);
        }

        /// <summary>Places a blade at `p`: a camera-facing picture (like the hero), UNIFORM scale (the held blade's size), turned in screen space so its
        /// tip (up in the texture) points along screen angle `screenDeg`. Never mirrored or sheared (user 11/12: it must look like the held blade).</summary>
        static void Place(SpriteRenderer r, Vector3 p, float screenDeg, float scale, int order)
        {
            Transform holder = r.transform.parent;
            holder.position = p;
            holder.rotation = HybridFxAssets.Billboard(screenDeg - 90f);
            holder.localScale = new Vector3(scale, scale, 1f);
            r.transform.localRotation = Quaternion.identity;
            r.sortingOrder = order;
        }

        /// <summary>Sword-light shards off the blade (ChatGPT 7: small 18-26 / s, big 5-8 / s), along the tangent 2.5-4 H/s, out 0.4-0.8 H/s, up.</summary>
        void EmitShards(float ms, Vector3 p, float deg, float speed)
        {
            if (shards == null) return;
            shardDebt += Time.deltaTime * Mathf.Lerp(20f, 42f, Mathf.InverseLerp(1.2f, 2.9f, speed)); // review r1 P1.4: +40 % (12-18 on screen at the peak)
            int n = host.Count(Mathf.FloorToInt(shardDebt));
            shardDebt -= Mathf.Floor(shardDebt);
            float a = deg * Mathf.Deg2Rad;
            Vector2 along = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), outward = new Vector2(-along.y, along.x);
            for (int i = 0; i < n; i++)
            {
                float roll = Random.value;
                bool big = roll < 0.25f;
                float vary = roll > 0.7f ? 0.8f : roll < 0.12f ? 1.15f : 1f;                      // r4 P2.3: 30 % 20 % smaller, 12 % 15 % larger
                Vector2 v = along * Random.Range(2.5f, 4f) * H * 0.35f + outward * Random.Range(0.4f, 0.8f) * H + Vector2.up * Random.Range(0.5f, 1.2f) * H;
                Vector3 at = p + HybridFxAssets.Vel(along * Random.Range(-0.45f, 0.45f) * H);
                shards.Emit(at, HybridFxAssets.Vel(v), (big ? Random.Range(0.28f, 0.36f) : Random.Range(0.13f, 0.26f)) * H * vary /* seen 0.09-0.18 / big 0.20-0.25 H: the shard fills ~70 % of its cell */, Color.white,
                    big ? Random.Range(0.22f, 0.35f) : Random.Range(0.18f, 0.3f), deg - 90f + Random.Range(-25f, 25f), Random.Range(-300f, 300f));
            }
        }

        /// <summary>The throw (user 11/12: the hand blade must vanish where the flying one appears): on the first flying frame, while the held blade
        /// is still drawn, turn the whole flight so it starts at the ring angle of the held blade's centre (height taken off on the flat view).</summary>
        void AlignToHeldBlade(float ms)
        {
            Vector3? c = hero.View.WeaponCenter;
            if (!c.HasValue) return;
            Vector2 d = (Vector2)c.Value - hero.Position;
            if (ClericLightFx.Deep) d = new Vector2(c.Value.x - hero.Position.x, c.Value.y - hero.Position.y);
            else { d.y -= HeightAt(ms); d.y /= ClericLightFx.Squash; }
            if (d.sqrMagnitude < 1f) return;
            float want = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            orbit.StartDeg += Mathf.DeltaAngle(orbit.AngleAt(ms), want);
        }

        void SetHidden(bool on)
        {
            if (hidden == on || hero == null || hero.View == null) return;
            hidden = on;
            hero.View.SkillHidesWeapon = on;
        }

        void OnDestroy() { if (hidden && hero != null && hero.View != null) hero.View.SkillHidesWeapon = false; }
    }
}
