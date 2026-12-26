using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// BM08 Eclipse Cataclysm beam V2 "Living Astral Beam" (23/12/2026; user: "tia chưởng xài nguyên sprite nên nhìn cứng đơ xấu quá"; plan by
    /// ChatGPT pham tan, docs/.../Battlemage/sprites/bm08-beam-fix-pham-tan.txt). The one-sprite T04 beam is replaced by 8 independent painted
    /// layers (beam-v2/, RGB as painted): B02 mantle + B01 core keep a fixed silhouette while the paint inside flows down
    /// (Shaders/EclipseCataclysmBeamFlow), B03 streaks race from the eclipse to the ground (BattlemageEclipseCataclysmBeamSparks), two B04 helix
    /// ribbons turn round the axis (x scale = cos of the turn, in front / behind the mantle by its sine), B05 crystal crown at the foot, B06 star
    /// flare on every damage tick, B07 arcs ringing out on the ground, B08 shards thrown on every tick. `--eclipse-beam-old` = the T04 beam.
    /// Timeline, u = ms after the first damage tick (5 ticks every SkillTable.BmEclipseTickGapMs = 120):
    ///   -55..0      the beam pours down from the eclipse (top-down reveal)
    ///   0           tick 1: crown pops 35 -> 115 -> 75 %, big flare, arcs, 4 shards; width 100 % then settles to 95 %
    ///   120/240/360 ticks 2-4: width pulse 108 / 112 / 116 %, flare, arcs, shards
    ///   480         tick 5: width 125 %, the biggest flare / arcs, 10 shards
    ///   510..650    the source is cut: the top drains down into the ground
    ///   590..720    core / mantle narrow to 45 % and dissolve (top first); crown fades. Gone at 720.
    /// Standing layers sort on the ground row of the strike centre (GameConfig.OrderBase), so props / units in front cover the foot and the
    /// ones behind are covered (the old beam sat on FxOrder and its foot looked planted on a rock in front).
    /// </summary>
    sealed class BattlemageEclipseCataclysmBeam
    {
        const float Gap = SkillTable.BmEclipseTickGapMs, Last = SkillTable.BmEclipseExtraTicks * SkillTable.BmEclipseTickGapMs;
        public const float End = Last + 240f;
        static readonly float[] WidthKick = { 0f, 0.08f, 0.12f, 0.16f, 0.25f };
        static readonly int FlowTimeId = Shader.PropertyToID("_FlowTime"), FlowSpeedId = Shader.PropertyToID("_FlowSpeed"), FlowSpanId = Shader.PropertyToID("_FlowSpan"),
            EdgeId = Shader.PropertyToID("_EdgeNoise"), RevealId = Shader.PropertyToID("_Reveal"), CutId = Shader.PropertyToID("_Cut"),
            DissolveId = Shader.PropertyToID("_Dissolve"), GlowId = Shader.PropertyToID("_Glow"), TexId = Shader.PropertyToID("_MainTex");

        readonly SpriteRenderer mantle, core, crown, flare;
        readonly SpriteRenderer[] helix = new SpriteRenderer[2], arcs = new SpriteRenderer[4];
        readonly Transform ground;
        readonly BattlemageEclipseCataclysmBeamSparks sparks;
        readonly MaterialPropertyBlock blk = new MaterialPropertyBlock();

        public BattlemageEclipseCataclysmBeam(Transform parent)
        {
            mantle = BattlemageEclipseCataclysmArt.MakeFlow(parent, "BeamMantle", BattlemageEclipseCataclysmArt.BMantle);
            core = BattlemageEclipseCataclysmArt.MakeFlow(parent, "BeamCore", BattlemageEclipseCataclysmArt.BCore);
            for (int i = 0; i < helix.Length; i++) helix[i] = BattlemageEclipseCataclysmArt.Make(parent, "BeamHelix" + i, BattlemageEclipseCataclysmArt.BHelix);
            crown = BattlemageEclipseCataclysmArt.Make(parent, "BeamCrown", BattlemageEclipseCataclysmArt.BCrown);
            flare = BattlemageEclipseCataclysmArt.Make(parent, "BeamFlare", BattlemageEclipseCataclysmArt.BFlare);
            ground = new GameObject("BeamGround").transform;
            ground.SetParent(parent, false);
            for (int i = 0; i < arcs.Length; i++) arcs[i] = BattlemageEclipseCataclysmArt.Make(ground, "BeamArc" + i, BattlemageEclipseCataclysmArt.BArc);
            sparks = new BattlemageEclipseCataclysmBeamSparks(parent);
        }

        /// <summary>Lays every layer at u (ms after the first tick). oh = eclipse height, R = circle radius, flash = the hybrid's tick flash.</summary>
        public void Lay(Vector2 centre, float u, float oh, float R, float flash, bool fxOn, float k)
        {
            bool deep = ClericLightFx.Deep, on = fxOn && u >= -55f && u < End;
            Quaternion tilt = deep ? View25D.Tilt : Quaternion.identity;
            float H = BattlemageLook.H, rise = deep ? ClericLightFx.PictureRise : 1f, bh = oh + 0.3f * H;
            int o = GameConfig.OrderBase(centre.y);
            mantle.enabled = core.enabled = crown.enabled = on;
            if (!on)
            {
                flare.enabled = helix[0].enabled = helix[1].enabled = false;
                foreach (SpriteRenderer a in arcs) a.enabled = false;
                sparks.Lay(centre, u, bh, 1f, fxOn && u >= 0f && u < End, k, o);
                return;
            }

            int tick = Mathf.Clamp(Mathf.FloorToInt(u / Gap), 0, WidthKick.Length - 1);
            float td = u - tick * Gap, env = u < 0f ? 0f : 1f - BattlemageEclipseCataclysmArt.Smooth(td / 130f);
            float narrow = Mathf.Lerp(1f, 0.45f, BattlemageEclipseCataclysmArt.Smooth((u - Last - 110f) / 130f));
            float width = (u < 0f ? 1f : Mathf.Lerp(1f, 0.95f, BattlemageEclipseCataclysmArt.Smooth(u / 100f))) * (1f + WidthKick[tick] * env) * narrow;
            float reveal = BattlemageEclipseCataclysmArt.Smooth((u + 55f) / 55f), cut = BattlemageEclipseCataclysmArt.Smooth((u - Last - 30f) / 140f);
            float dissolve = BattlemageEclipseCataclysmArt.Smooth((u - Last - 110f) / 130f), sec = u * 0.001f;
            Vector3 foot = Stand(centre, Vector2.zero, deep);

            // mantle + core: fixed silhouettes, the paint flows down inside; the core's width breathes +-10 % (115 ms)
            Place(mantle, foot, tilt, 3.2f * H * width, bh * rise, o + 8);
            Flow(mantle, 0.95f * k, sec, 3.6f, 0.5f, 0.05f, reveal, cut, dissolve, 0.35f * flash);
            Place(core, foot, tilt, 1.0f * H * width * (1f + 0.1f * Mathf.Sin(u * 0.0546f)), bh * rise, o + 10);
            Flow(core, 0.9f * k, sec, 5f, 0.6f, 0.04f, reveal, cut, dissolve, 0.5f * flash);

            // two helix ribbons turning round the axis (320 ms a turn): x scale = cos, in front of the mantle while the sine is positive
            float live = BattlemageEclipseCataclysmArt.Smooth(u / 60f) * (1f - cut);
            for (int i = 0; i < helix.Length; i++)
            {
                float ph = u * (2f * Mathf.PI / 320f) + i * 1.9f, c = Mathf.Cos(ph);
                bool front = Mathf.Sin(ph) > 0f;
                helix[i].enabled = live > 0.01f;
                float hh = 0.42f * bh;
                Vector3 at = Stand(centre, new Vector2(0f, (0.3f + 0.36f * i) * bh), deep);
                Place(helix[i], at, tilt, 1.9f * H * width * c, hh * rise, o + (front ? 11 : 7));
                BattlemageEclipseCataclysmArt.Set(helix[i], blk, live * (front ? 0.9f : 0.55f) * k, 1f, 0f, 0f, 0f, front ? 0.2f * flash : 0f);
            }

            // crystal crown at the foot: pops 35 -> 115 -> 75 %, a smaller pop on every later tick, the last one the strongest
            float pop = u < 0f ? 0f : u < 60f ? Mathf.Lerp(0.35f, 1.15f, BattlemageEclipseCataclysmArt.Smooth(u / 60f))
                : u < 150f ? Mathf.Lerp(1.15f, 0.75f, BattlemageEclipseCataclysmArt.Smooth((u - 60f) / 90f)) : 0.75f;
            if (tick >= 1 && u >= 0f) pop += (tick == WidthKick.Length - 1 ? 0.3f : 0.15f) * env;
            float cw = 2.8f * H * pop;
            crown.enabled = u >= 0f;
            Place(crown, foot, tilt, cw, cw * Aspect(crown) * rise, o + 12);
            BattlemageEclipseCataclysmArt.Set(crown, blk, (1f - BattlemageEclipseCataclysmArt.Smooth((u - Last - 80f) / 160f)) * k, 1f, 0f, 0f, 0f, 0.4f * flash);

            LayFlare(centre, u, H, deep, tilt, rise, k, o);
            LayArcs(centre, u, R, deep, k, o);
            sparks.Lay(centre, u, bh, width, u >= 0f, k, o);
        }

        /// <summary>B06: a 30 ms star flash on every tick (tick 1 big, tick 5 the biggest), 60 ms tail.</summary>
        void LayFlare(Vector2 centre, float u, float H, bool deep, Quaternion tilt, float rise, float k, int o)
        {
            float best = 0f, size = 0f; int which = 0;
            for (int i = 0; i < WidthKick.Length; i++)
            {
                float d = u - i * Gap;
                if (d < 0f || d >= 90f) continue;
                float a = d < 30f ? 1f : 1f - BattlemageEclipseCataclysmArt.Smooth((d - 30f) / 60f);
                if (a <= best) continue;
                best = a; which = i;
                size = (i == 0 ? 2.6f : i == WidthKick.Length - 1 ? 3.0f : 1.7f) * H * Mathf.Lerp(0.6f, 1f, BattlemageEclipseCataclysmArt.Smooth(d / 35f));
            }
            flare.enabled = best > 0.01f;
            if (!flare.enabled) return;
            Place(flare, Stand(centre, new Vector2(0f, 0.5f * H), deep), tilt * Quaternion.Euler(0f, 0f, which * 23f), size, size * Aspect(flare) * rise, o + 13);
            BattlemageEclipseCataclysmArt.Set(flare, blk, best * 0.95f * k, 1f, 0f, 0f, 0f, 0.3f);
        }

        /// <summary>B07: two arcs per tick ring out on the ground (160 ms, turning 35 deg, dissolving along their length); even / odd ticks use
        /// their own pair so a ring is never cut short by the next tick.</summary>
        void LayArcs(Vector2 centre, float u, float R, bool deep, float k, int o)
        {
            ground.position = new Vector3(centre.x, centre.y, 0f);
            ground.rotation = Quaternion.identity;
            ground.localScale = new Vector3(1f, deep ? 1f : ClericLightFx.Squash, 1f);
            for (int a = 0; a < arcs.Length; a++) arcs[a].enabled = false;
            for (int i = 0; i < WidthKick.Length; i++)
            {
                float d = u - i * Gap;
                if (d < 0f || d >= 160f) continue;
                float x = d / 160f, m = 1f - (1f - x) * (1f - x), size = 2f * R * Mathf.Lerp(0.3f, i == WidthKick.Length - 1 ? 1.05f : 0.8f, m);
                for (int j = 0; j < 2; j++)
                {
                    SpriteRenderer r = arcs[(i % 2) * 2 + j];
                    r.enabled = true;
                    r.transform.localPosition = Vector3.zero;
                    r.transform.localRotation = Quaternion.Euler(0f, 0f, i * 67f + j * 180f + 35f * m);
                    r.transform.localScale = new Vector3(size, size * Aspect(r), 1f);
                    r.sortingOrder = o - 2;
                    BattlemageEclipseCataclysmArt.Set(r, blk, (1f - x * x) * 0.9f * k, 1f, 0f, BattlemageEclipseCataclysmArt.Smooth((x - 0.4f) / 0.6f), 0f, 0.2f);
                }
            }
        }

        void Flow(SpriteRenderer r, float alpha, float sec, float speed, float span, float edge, float reveal, float cut, float dissolve, float glow)
        {
            r.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            r.GetPropertyBlock(blk);
            blk.SetTexture(TexId, r.sprite.texture);
            blk.SetFloat(FlowTimeId, sec); blk.SetFloat(FlowSpeedId, speed); blk.SetFloat(FlowSpanId, span); blk.SetFloat(EdgeId, edge);
            blk.SetFloat(RevealId, reveal); blk.SetFloat(CutId, cut); blk.SetFloat(DissolveId, dissolve); blk.SetFloat(GlowId, glow);
            r.SetPropertyBlock(blk);
        }

        static float Aspect(SpriteRenderer r) { return r.sprite.rect.height / r.sprite.rect.width; }

        /// <summary>World point of a standing picture offset from the ground centre (deep maps: tilted picture plane).</summary>
        internal static Vector3 Stand(Vector2 centre, Vector2 off, bool deep) { return deep ? ClericLightFx.PicturePoint(centre, off) : new Vector3(centre.x + off.x, centre.y + off.y, 0f); }

        /// <summary>Billboard placement: width w (negative = mirrored), height h in units.</summary>
        internal static void Place(SpriteRenderer r, Vector3 pos, Quaternion rot, float w, float h, int order)
        {
            r.transform.position = pos;
            r.transform.rotation = rot;
            r.transform.localScale = new Vector3(w, h / Aspect(r), 1f);
            r.sortingOrder = order;
        }
    }
}
