using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// BM04 Moon Prison, HYBRID picture (23/12/2026, ChatGPT pham tan plan bm-hybrid-plan-pham-tan.txt "BM04"): the cage is built from the hand-painted
    /// pieces (T01 seal, T02 moon pillar x6, T05 barrier panel x6, T03 moon crown, T04 star garland x6) on SpriteRenderers with Shaders/MoonPrisonSprite,
    /// colours untouched; stars / fragments are particles (BattlemageMoonPrisonParticles). Clock t = ms from the lock S (SkillTable.BmPrisonLockMs):
    ///   0 .. 220    seal reveals round 360 deg under the spot (angular wipe, ground ellipse), small flash;
    ///   40 .. 580   six pillars rise on the rim, 35 ms apart (vertical wipe + grow 55 -> 100 %), back ones sorted behind the prisoners, front ones in front;
    ///   230 .. 530  faint barrier panels (alpha 0.14) rise between the pillars;
    ///   300 .. 540  crown drops from above and closes the top (flash 30 ms), 380 .. 700 garlands hang between pillar tops;
    ///   hold .. BmPrisonHoldMs: all HOLDS: pillars sway 1.3 deg, garlands swing 3 deg, crown bobs, seal turns, energy bands run up pillars / panels
    ///     (flow 0.30), stars drift up inside the cage; the monsters inside stay visible (panels 0.14, pillars stand on the rim);
    ///   hold (= release): 35 ms flash, then pillars / panels / crown / garlands erode (noise dissolve 30 -> 310 ms) while moon fragments fly out
    ///     and fade and gold stars burst; seal fades 60 -> 420 ms; gone at hold + 800.
    /// Gameplay is untouched: this only draws. Old picture: command-line flag `--prison-old` (BattlemageMoonPrisonCageFx).
    /// </summary>
    public sealed partial class BattlemageMoonPrisonSpriteCage : MonoBehaviour
    {
        const int N = 6;
        const float ReleaseTail = 800f;

        Vector2 center;
        float r, hp, hold, clock, aspectPillar;
        bool far;
        BattlemageMoonPrisonPiece seal, crown;
        readonly BattlemageMoonPrisonPiece[] pillars = new BattlemageMoonPrisonPiece[N], panels = new BattlemageMoonPrisonPiece[N], garlands = new BattlemageMoonPrisonPiece[N];
        // garland k hangs between pillar k and k+1: ground midpoint offset from the centre, width, tilt, whether it is on the front half
        readonly Vector2[] gMid = new Vector2[N];
        readonly float[] gWidth = new float[N], gTilt = new float[N];
        readonly bool[] gFront = new bool[N];
        BattlemageMoonPrisonParticles particles;

        /// <summary>Builds the cage at ground point `center`, ring radius `r` units, standing `hold` ms (null when the painted pieces are missing).</summary>
        public static BattlemageMoonPrisonSpriteCage Spawn(Transform parent, Vector2 center, float r, float hold, float dim)
        {
            if (!BattlemageMoonPrisonPiece.Ready) return null;
            var go = new GameObject("BmMoonPrisonSprites");
            if (parent != null) go.transform.SetParent(parent, false);
            var c = go.AddComponent<BattlemageMoonPrisonSpriteCage>();
            c.Init(center, r, hold, ClericLightFx.TierOf(dim) == FxTier.Far);
            return c;
        }

        void Init(Vector2 center, float r, float hold, bool far)
        {
            this.center = center; this.r = r; this.hold = hold; this.far = far;
            hp = 2.3f * BattlemageLook.H;
            aspectPillar = BattlemageMoonPrisonPiece.Aspect(BattlemageMoonPrisonPiece.Pillar);
            Transform t = transform;
            seal = new BattlemageMoonPrisonPiece(t, BattlemageMoonPrisonPiece.Seal, new Vector2(0.5f, 0.5f), true);
            crown = new BattlemageMoonPrisonPiece(t, BattlemageMoonPrisonPiece.Crown, new Vector2(0.5f, 0.02f), false);
            for (int k = 0; k < N; k++)
            {
                pillars[k] = new BattlemageMoonPrisonPiece(t, BattlemageMoonPrisonPiece.Pillar, new Vector2(0.5f, 0.095f), false);
                panels[k] = new BattlemageMoonPrisonPiece(t, BattlemageMoonPrisonPiece.Panel, new Vector2(0.5f, 0.04f), false);
                garlands[k] = new BattlemageMoonPrisonPiece(t, BattlemageMoonPrisonPiece.Garland, new Vector2(0.5f, 0.8f), false);
                Vector2 a = ClericLightFx.GroundRing(Angle(k), r), b = ClericLightFx.GroundRing(Angle(k + 1), r);
                float dx = b.x - a.x, dy = (b.y - a.y) * (ClericLightFx.Deep ? 0.6f : 1f);
                if (dx < 0f) { dx = -dx; dy = -dy; }
                gMid[k] = (a + b) * 0.5f;
                gWidth[k] = Mathf.Max(dx * 1.05f, 0.9f * BattlemageLook.H);
                gTilt[k] = Mathf.Clamp(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, -25f, 25f);
                gFront[k] = gMid[k].y < -0.2f * r;
            }
            particles = new BattlemageMoonPrisonParticles(t, far);
        }

        static float Angle(int k) { return k * Mathf.PI * 2f / N; }
        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        /// <summary>Order of an upright piece standing at ground y: behind the prisoners on the back / side half, in front on the front half.</summary>
        static int OrderAt(float y, bool front, int nudge) { return GameConfig.OrderBase(y) + (front ? 14 : -4) + nudge; }

        void Update()
        {
            clock += GameClock.Dt * 1000f;
            if (clock > hold + ReleaseTail) { Destroy(gameObject); return; }
            Draw(clock);
            Sparks(clock);
        }

        void Draw(float t)
        {
            float rel = t - hold, out01 = Smooth((rel - 250f) / 90f), dis = Smooth((rel - 30f) / 280f);
            float alphaOut = 1f - out01;
            float flash = rel >= 0f && rel < 35f ? 0.5f : 0f;                 // release flash (normal skill 20-30 ms, never white blob)
            if (rel > 360f) { HideAll(); return; }

            // seal: angular reveal 0 -> 220 ms, turns slowly, fades 60 -> 420 ms after the release
            float sealOut = 1f - Smooth((rel - 60f) / 360f), sealPulse = 0.94f + 0.06f * Mathf.Sin(t * 0.004f);
            seal.PlaceGround(center, 2f * r / 0.86f, t * 0.006f, UltimateFx.GroundFxOrder + 3);
            seal.Look(sealOut * sealPulse, 2, Smooth(t / 220f), 0f, t < 60f ? 0.4f : 0f);

            for (int k = 0; k < N; k++)
            {
                float a = Angle(k), cx = Mathf.Cos(a);
                Vector2 g = ClericLightFx.GroundRing(a, r), foot = center + g;
                bool front = g.y < -0.2f * r;
                // pillar: vertical wipe + grow, then sway; energy band runs up it during the hold
                float t0 = 40f + 35f * k, u = Smooth((t - t0) / 330f), h = hp * (0.55f + 0.45f * u);
                float sway = u >= 1f ? Mathf.Sin(t * 0.0016f + k * 1.1f) * 1.3f : 0f;
                float flowAmt = 0.3f * Smooth((t - 420f) / 150f) * (1f - dis);
                pillars[k].PlaceUpright(foot, 0f, 6f * cx + sway, h * aspectPillar, h, cx >= 0f, OrderAt(foot.y, front, 0));
                pillars[k].Look(Mathf.Clamp01((t - t0) / 110f) * alphaOut, 1, u, dis, flash, Mathf.Repeat(t * 0.00125f + k * 0.17f, 1.4f) - 0.2f, flowAmt);

                // barrier panel between pillar k and k+1: faint (0.14), rises after the pillars
                float a2 = a + Mathf.PI / N;
                Vector2 g2 = ClericLightFx.GroundRing(a2, r * 0.98f), foot2 = center + g2;
                float tp = 230f + 30f * k, up = Smooth((t - tp) / 300f);
                float ph = hp * 0.92f, panelAlpha = 0.14f * (0.85f + 0.15f * Mathf.Sin(t * 0.003f + k)) * Smooth((t - tp) / 220f) * (1f - Smooth(rel / 180f));
                panels[k].PlaceUpright(foot2, 0f, 0f, ph * BattlemageMoonPrisonPiece.Aspect(BattlemageMoonPrisonPiece.Panel) * 1.35f, ph, false, OrderAt(foot2.y, g2.y < -0.2f * r, -2));
                panels[k].Look(panelAlpha, 1, up, 0f, 0f, Mathf.Repeat(t * 0.0011f + k * 0.21f, 1.4f) - 0.2f, 0.25f);

                // garland between the pillar tops: hangs down (grow 35 -> 100 %), swings, erodes at the release
                float tg = 380f + 30f * k, gu = Smooth((t - tg) / 240f), gh = gWidth[k] / BattlemageMoonPrisonPiece.Aspect(BattlemageMoonPrisonPiece.Garland) * (0.35f + 0.65f * gu) * 0.9f;
                Vector2 gf = center + gMid[k];
                garlands[k].PlaceUpright(gf, 0.86f * hp, gTilt[k] + 3f * Mathf.Sin(t * 0.0021f + k * 1.3f) * gu, gWidth[k] * 0.9f, gh, false, OrderAt(gf.y, gFront[k], 1));
                garlands[k].Look(gu * alphaOut, 0, 1f, dis, flash * 0.6f);
            }

            // crown: drops 0.35 H and scales 60 -> 100 % onto the top (300 -> 540 ms), 30 ms flash when closed, bobs, then lifts and erodes
            float uc = Smooth((t - 300f) / 240f), H = BattlemageLook.H, cw = 0.72f * r, ch = cw / BattlemageMoonPrisonPiece.Aspect(BattlemageMoonPrisonPiece.Crown) * (0.6f + 0.4f * uc);
            float cy = hp * 0.93f + (1f - uc) * 0.35f * H + 0.03f * H * Mathf.Sin(t * 0.003f) + Mathf.Max(0f, rel) * 0.012f;
            crown.PlaceUpright(center, cy, 0f, cw * (0.6f + 0.4f * uc), ch, false, FeelConfig.FxOrder - 18);
            crown.Look(uc * alphaOut, 0, 1f, dis, t > 540f && t < 570f ? 0.45f : flash);
        }

        void HideAll()
        {
            seal.Look(0f); crown.Look(0f);
            for (int k = 0; k < N; k++) { pillars[k].Look(0f); panels[k].Look(0f); garlands[k].Look(0f); }
        }
    }
}
