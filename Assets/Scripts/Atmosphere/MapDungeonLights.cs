using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Dungeon local lighting (Rootburrow B2, "Arcane Bioluminescent Cavern"): the light sources are the map's own props (rune orb, obelisk, crystals, mushrooms), found by name.
    /// Per source: an emissive child sprite from a mask cut out of the prop art (same sorting as the prop), a source glow (sorts just over the prop) and a ground light (under every unit);
    /// all breathe with a fixed phase. Only the best sources in view are lit (quality caps, hysteresis, 0.5 s fades). Extras: soft foot shadows under props (multiply), Prop Light Response
    /// (pillars, rocks, roots near a source take its colour on their lower body, up to 2 sources), the Player Light Dungeon profile (cool, weak, steps back near sources) and the
    /// entity query used by MapEntityShade. Dev flags: `--atm-off dg-ground,dg-glow,dg-emissive,dg-feet,dg-response,dg-player` (each part alone), `--atm-no-playerlight`.
    /// </summary>
    public sealed class MapDungeonLights : MonoBehaviour
    {
        const float U = 0.3f;   // map units per 720p px
        internal sealed class Src
        {
            public MapAtmosphereConfig.DungeonKind K; public Vector2 Foot; public float H, Phase, Period, Vis, GVis, Score, Lvl = 1f, R;
            public SpriteRenderer Prop, Ground, Glow; public Material EmMat; public Color GC, LC, EC; public bool EmOn; public float Pulse, Knee = 1f; public bool Pick, PickGlow;
        }
        sealed class Foot { public MapAtmosphereConfig.FootShadow F; public Vector2 Pos; public SpriteRenderer Sr; public float Vis, Score; public bool Pick; public Material Mat; }
        sealed class Resp { public SpriteRenderer Sr; public Vector2 Pos; public float H, HalfW, Last = -1f, LastDir; public Src[] Near; }

        static MapDungeonLights current;
        public static bool Active { get { return current != null; } }
        internal static float BossK, LastBossGround = 1f; internal static bool LastBossGroundSet; internal static Vector2 BossPos;   // set by MapDungeonAir: 0..1 how much the hero is in the boss room, and where the boss stands
        internal static List<Src> Sources { get { return current != null ? current.srcs : null; } }
        internal static MapAtmosphereConfig.Dungeon Cfg { get { return current != null ? current.D : null; } }
        MapAtmosphereConfig.Dungeon D; Camera cam; readonly List<Src> srcs = new List<Src>(); readonly List<Foot> feet = new List<Foot>(); readonly List<Resp> resp = new List<Resp>();
        Material mGround, mGlow, mFoot; readonly List<Material> mats = new List<Material>(); SpriteRenderer player; float playerVis, nextResp; Color playerTint;
        static readonly int WarmCol = Shader.PropertyToID("_WarmColor"), WarmStr = Shader.PropertyToID("_WarmStrength"), SwayH = Shader.PropertyToID("_SwayH"), WarmBright = Shader.PropertyToID("_WarmBright"), WarmDir = Shader.PropertyToID("_WarmDirX"), WarmHalfW = Shader.PropertyToID("_WarmHalfW"),
            EmAmt = Shader.PropertyToID("_EmAmt"), EmAmt2 = Shader.PropertyToID("_EmAmt2"), EmCol = Shader.PropertyToID("_EmColor"), EmGain = Shader.PropertyToID("_EmGain"), EmLit = Shader.PropertyToID("_EmLit");
        readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock(), emBlock = new MaterialPropertyBlock();

        public static void Create(Transform parent, MapAtmosphereConfig cfg, Transform mapRoot)
        {
            if (cfg.dungeon == null || cfg.dungeon.kinds == null) return;
            var go = new GameObject("DungeonLights"); go.transform.SetParent(parent, false);
            var m = go.AddComponent<MapDungeonLights>(); m.D = cfg.dungeon; current = m; entAmbSet = false;
            m.Build(go.transform, mapRoot);
        }

        Material Mat(string shader, float mode, BlendMode src, BlendMode dst, float gain, float gamma)
        {
            Shader sh = Resources.Load<Shader>(shader); if (sh == null) return null;
            var mt = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            if (shader.EndsWith("SpriteScreen")) { mt.SetFloat("_Mode", mode); mt.SetInt("_SrcBlend", (int)src); mt.SetInt("_DstBlend", (int)dst); mt.SetFloat("_Intensity", gain); mt.SetFloat("_Gamma", gamma); }
            else { mt.SetFloat("_Gain", gain); mt.SetFloat("_Gamma", gamma); }
            mats.Add(mt); return mt;
        }
        enum BlendMode { One = (int)UnityEngine.Rendering.BlendMode.One, OneMinusDst = (int)UnityEngine.Rendering.BlendMode.OneMinusDstColor, SrcAlpha = (int)UnityEngine.Rendering.BlendMode.SrcAlpha, OneMinusSrcAlpha = (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha }

        readonly List<Sprite> madeSprites = new List<Sprite>();
        Sprite Soft(string path)
        {
            Texture2D t = string.IsNullOrEmpty(path) ? null : SpriteSheet.TryLoad(path); if (t == null) return null;
            Sprite sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * 0.5f, t.width); madeSprites.Add(sp); return sp;   // 1 world unit wide
        }

        SpriteRenderer Quad(Transform parent, string name, Sprite sp, Material mt, int order, Vector2 pos, float wU, float hU)
        {
            SpriteRenderer r = ProceduralSprites.Child(parent, name, sp); r.sharedMaterial = mt; r.sortingOrder = order; r.enabled = false;
            r.transform.position = new Vector3(pos.x, pos.y, 0f); r.transform.localScale = new Vector3(wU / sp.bounds.size.x, hU / sp.bounds.size.y, 1f); return r;
        }

        void Build(Transform root, Transform mapRoot)
        {
            Sprite gs = Soft(D.groundTex), ls = Soft(D.glowTex), ss = Soft(D.shadowTex);
            bool off = false;
            var byName = new Dictionary<string, MapAtmosphereConfig.DungeonKind>();
            foreach (var k in D.kinds) byName[k.prop] = k;
            var feetBy = new Dictionary<string, MapAtmosphereConfig.FootShadow>();
            if (D.feet != null) foreach (var f in D.feet) feetBy[f.prop] = f;
            var respSet = new HashSet<string>(D.respProps ?? new string[0]);
            var kindMats = new Dictionary<MapAtmosphereConfig.DungeonKind, Material[]>();
            var feetMats = new Dictionary<MapAtmosphereConfig.FootShadow, Material>();
            var emMats = new Dictionary<MapAtmosphereConfig.DungeonKind, Material>();
            foreach (SpriteRenderer pr in mapRoot.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (pr.sprite == null || pr.transform.parent != mapRoot) continue;
                string n = pr.name; Vector2 foot = pr.transform.position; float ph = pr.sprite.bounds.size.y * pr.transform.localScale.y;
                MapAtmosphereConfig.DungeonKind k; MapAtmosphereConfig.FootShadow fs;
                if (byName.TryGetValue(n, out k) && !MapAtmosphereDebug.LayerOff("dg-" + n))   // --atm-off dg-rbRuneOrb: one kind alone (A/B per source type)
                {
                    Material[] mm;
                    if (!kindMats.TryGetValue(k, out mm))
                        kindMats[k] = mm = new[] { Mat("Shaders/SpriteScreen", 0, BlendMode.One, BlendMode.One, k.gGain, k.gGamma), Mat("Shaders/SpriteScreen", 0, BlendMode.One, BlendMode.One, k.glGain, k.glGamma),
                            null };
                    var s = new Src { K = k, Foot = foot, H = ph, Prop = pr, Phase = Hash(foot) * 6.2832f, R = Mathf.Max(k.respR * 1.2f, k.gW * U * D.groundSize * 0.5f) };
                    s.Period = Mathf.Lerp(k.perMin, k.perMax, Hash(foot + Vector2.one * 7.3f));
                    ColorUtility.TryParseHtmlString(k.emTint, out s.EC); ColorUtility.TryParseHtmlString(k.groundTint, out s.GC); ColorUtility.TryParseHtmlString(k.glowTint, out s.LC);
                    if (gs != null && mm[0] != null && !MapAtmosphereDebug.LayerOff("dg-g-" + n)) s.Ground = Quad(root, "dg-ground", gs, mm[0], GameConfig.GroundOrder + 7, foot + Vector2.up * 1.5f, k.gW * U * D.groundSize, k.gH * U * D.groundSize);
                    if (ls != null && mm[1] != null) s.Glow = Quad(root, "dg-glow", ls, mm[1], k.glowBehind ? pr.sortingOrder - 1 : pr.sortingOrder + 2, foot + Vector2.up * ph * k.glUp, k.glW * U * D.glowSize, k.glH * U * D.glowSize);
                    if (!string.IsNullOrEmpty(k.emTex) && MapAtmosphere.GroundMaterial != null)   // emissive inside the prop's own shader (no child renderer): one material per kind, mask in _EmTex
                    {
                        Texture2D et = SpriteSheet.TryLoad(k.emTex);
                        if (et != null)
                        {
                            Material em; if (!emMats.TryGetValue(k, out em)) { em = new Material(MapAtmosphere.GroundMaterial) { hideFlags = HideFlags.HideAndDontSave, name = "DungeonEmissive_" + k.prop }; em.SetTexture("_EmTex", et); mats.Add(em); emMats[k] = em; }
                            s.EmMat = em; pr.sharedMaterial = em;
                        }
                    }
                    srcs.Add(s);
                }
                else if (feetBy.TryGetValue(n, out fs) && ss != null)
                {
                    Material mt; if (!feetMats.TryGetValue(fs, out mt)) feetMats[fs] = mt = Mat("Shaders/AtmosphereMultiply", 0, BlendMode.One, BlendMode.One, fs.gain, fs.gamma);
                    var f = new Foot { F = fs, Pos = foot, Mat = mt };
                    if (mt != null) { f.Sr = Quad(root, "dg-foot", ss, mt, GameConfig.GroundOrder + 6, foot + Vector2.up * 1f, fs.wPx * U * D.shadowSize, fs.hPx * U * D.shadowSize); Color tc; ColorUtility.TryParseHtmlString(fs.tint, out tc); f.Sr.color = new Color(tc.r, tc.g, tc.b, 0f); feet.Add(f); }
                }
                if (respSet.Contains(n)) resp.Add(new Resp { Sr = pr, Pos = foot, H = ph, HalfW = pr.sprite.bounds.extents.x });
            }
            if (D.points != null)   // sources that are part of the painting (Thornheart: mushrooms, root door): same quads, no prop to sort with
                foreach (var pt in D.points)
                {
                    MapAtmosphereConfig.DungeonKind k; if (!byName.TryGetValue(pt.kind, out k) || MapAtmosphereDebug.LayerOff("dg-" + pt.kind)) continue;
                    Material[] mm; if (!kindMats.TryGetValue(k, out mm)) kindMats[k] = mm = new[] { Mat("Shaders/SpriteScreen", 0, BlendMode.One, BlendMode.One, k.gGain, k.gGamma), Mat("Shaders/SpriteScreen", 0, BlendMode.One, BlendMode.One, k.glGain, k.glGamma), null };
                    Vector2 foot = new Vector2(pt.x, GameConfig.MapH - pt.y);
                    var s = new Src { K = k, Foot = foot, H = k.pointH, Phase = Hash(foot) * 6.2832f, R = Mathf.Max(k.respR * 1.2f, k.gW * U * D.groundSize * 0.5f) };
                    s.Period = Mathf.Lerp(k.perMin, k.perMax, Hash(foot + Vector2.one * 7.3f));
                    ColorUtility.TryParseHtmlString(k.groundTint, out s.GC); ColorUtility.TryParseHtmlString(k.glowTint, out s.LC);
                    if (gs != null && mm[0] != null && !MapAtmosphereDebug.LayerOff("dg-g-" + pt.kind)) s.Ground = Quad(root, "dg-ground", gs, mm[0], GameConfig.GroundOrder + 7, foot, k.gW * U * D.groundSize, k.gH * U * D.groundSize);
                    if (ls != null && mm[1] != null) s.Glow = Quad(root, "dg-glow", ls, mm[1], GameConfig.GroundOrder + 8, foot + Vector2.up * k.pointH * k.glUp, k.glW * U * D.glowSize, k.glH * U * D.glowSize);
                    srcs.Add(s);
                }
            for (int i = resp.Count - 1; i >= 0; i--)   // Prop Light Response only for props a source can reach: static near lists (no per-frame scan of all sources)
            {
                var near = new List<Src>(); Vector2 mid = resp[i].Pos + Vector2.up * resp[i].H * 0.25f;
                foreach (Src sc in srcs) if ((mid - sc.Foot).magnitude < sc.R) near.Add(sc);
                if (near.Count == 0) resp.RemoveAt(i); else resp[i].Near = near.ToArray();
            }
            Material pm = Mat("Shaders/SpriteScreen", 0, BlendMode.One, BlendMode.One, D.pGain, D.pGamma);
            if (gs != null && pm != null) { player = Quad(root, "dg-player-light", gs, pm, GameConfig.GroundOrder + 8, Vector2.zero, D.pW * U * D.pSize, D.pH * U * D.pSize); ColorUtility.TryParseHtmlString(D.pTint, out playerTint); }
            if (!ReleaseBuild.IsRelease) Debug.Log("[atm] dungeon sources " + srcs.Count + ", foot shadows " + feet.Count + ", response props " + resp.Count);
            if (off) enabled = false;
        }

        static float Hash(Vector2 p) { float h = Mathf.Sin(p.x * 12.9898f + p.y * 78.233f) * 43758.5453f; return h - Mathf.Floor(h); }

        void OnDestroy() { foreach (Sprite sp in madeSprites) if (sp != null) Destroy(sp); foreach (Material m in mats) if (m != null) Destroy(m); if (current == this) current = null; }

        // ---- queries for MapEntityShade / Player Light ----
        /// <summary>Warm tint strength, tint colour and brightness boost a unit at `pos` (world) gets from the nearest sources (falloff (1-d/R)^2, x breathing).</summary>
        public static float EntityLight(Vector2 pos, out Color tint, out float boost)
        {
            tint = Color.white; boost = 0f; if (current == null) return 0f;
            // the two strongest sources at the footprint blend by strength (Harmony R3: max 2 sources per unit); the caller clamps the total
            float t1 = 0f, t2 = 0f; Color c1 = Color.white, c2 = Color.white;
            foreach (Src s in current.srcs)
            {
                float d = (pos - s.Foot).magnitude / s.R; if (d >= 1f) continue;
                float f = (1f - d) * (1f - d) * s.Lvl;
                float t = s.K.entTint * Mathf.Pow(1f - d, 1.2f) * s.Lvl;   // Local Light V1.1: falloff gamma 1.2 from the ground-light radius (the brightness boost below keeps its own squared falloff)
                if (t > t1) { t2 = t1; c2 = c1; t1 = t; c1 = s.LC; } else if (t > t2) { t2 = t; c2 = s.LC; }
                boost = Mathf.Max(boost, s.K.entBoost * f);
            }
            if (current.D.shaftEntTint > 0f)
            {
                float ts = current.D.shaftEntTint * MapDungeonSanctuary.ShaftAt(pos); Color cs = new Color(1f, 0.88f, 0.64f);   // #FFE1A3
                if (ts > t1) { t2 = t1; c2 = c1; t1 = ts; c1 = cs; } else if (ts > t2) { t2 = ts; c2 = cs; }
            }
            float sum = t1 + t2; if (sum <= 0f) return 0f;
            tint = Color.Lerp(c1, c2, t2 / sum);
            return sum;
        }

        public static float TintClamp { get { return EntityHarmony.LocalActive || !MapAtmosphereDebug.LayerOff("local-light") ? current.D.entTintClamp : Mathf.Min(0.08f, current.D.entTintClamp); } }
        public static float BoostClamp { get { return current.D.entBoostClamp; } }
        public static float InSec { get { return current.D.entIn; } }
        public static float OutSec { get { return current.D.entOut; } }
        static Color entAmb; static bool entAmbSet;

        /// <summary>Ambient colour of a unit in the dungeon: brightness floor (player 0.88, monster 0.86, boss 0.92) x faint ambient tint; never darker than that (spec 8.1). FX / HUD never go through here.</summary>
        public static Color EntityBase(Transform t, bool hero)
        {
            MapAtmosphereConfig.Dungeon d = current.D;
            if (!entAmbSet) { ColorUtility.TryParseHtmlString(d.entTint, out entAmb); entAmbSet = true; }
            float mul = d.entPlayer, ts = d.entTintPlayer;
            if (!hero) { Monster m = t.GetComponent<Monster>(); bool boss = m != null && m.IsBossUnit; mul = boss ? d.entBoss : d.entMonster; ts = boss ? d.entTintBoss : d.entTintMonster; }
            Color c = Color.Lerp(Color.white, entAmb, ts) * mul; c.a = 1f; return c;
        }

        static float Contribution(Vector2 pos)
        {
            float sum = 0f; foreach (Src s in current.srcs) { float d = (pos - s.Foot).magnitude / s.R; if (d < 1f) sum += s.K.lumP90 * (1f - d) * (1f - d) * s.Lvl; }
            return sum;
        }

        void LateUpdate()
        {
            var mark = MapAtmosphereStats.Start();
            if (cam == null) cam = Camera.main; if (cam == null) { MapAtmosphereStats.Stop(mark); return; }
            float t = Time.time, dt = Time.deltaTime, vh = cam.orthographicSize, vw = vh * cam.aspect; Vector2 cc = cam.transform.position;
            AtmosphereQuality.Level q = AtmosphereQuality.Current;
            int gTot = q == AtmosphereQuality.Level.High ? D.groundCapH : q == AtmosphereQuality.Level.Medium ? D.groundCapM : D.groundCapL;
            int glTot = q == AtmosphereQuality.Level.High ? D.glowCapH : q == AtmosphereQuality.Level.Medium ? D.glowCapM : D.glowCapL;
            bool offG = MapAtmosphereDebug.LayerOff("dg-ground"), offL = MapAtmosphereDebug.LayerOff("dg-glow"), offE = MapAtmosphereDebug.LayerOff("dg-emissive");
            // candidates in view (the light radius counts, not only the prop), breathing level, emissive
            candG.Clear(); candL.Clear();
            foreach (Src s in srcs)
            {
                s.Lvl = 1f + s.K.breath * Mathf.Sin(t * 6.2832f / s.Period + s.Phase); s.Pick = s.PickGlow = false;
                float dx = Mathf.Abs(s.Foot.x - cc.x), dy = Mathf.Abs(s.Foot.y + s.H * 0.5f - cc.y);
                bool near = dx < vw + s.R && dy < vh + s.R;
                if (s.EmMat != null)
                {
                    bool on = !offE && dx < vw + 20f && dy < vh + s.H;
                    if (on) { emBlock.SetFloat(EmAmt, s.K.emAlpha * s.Lvl); emBlock.SetFloat(EmAmt2, s.K.em2Alpha * s.Lvl); emBlock.SetColor(EmCol, s.EC); emBlock.SetFloat(EmGain, s.K.emGain); emBlock.SetFloat(EmLit, s.K.emLit ? 1f : 0f); s.Prop.SetPropertyBlock(emBlock); s.EmOn = true; }
                    else if (s.EmOn) { emBlock.Clear(); s.Prop.SetPropertyBlock(emBlock); s.EmOn = false; }
                }
                if (!near) continue;
                float d2 = (s.Foot - cc).sqrMagnitude;
                s.Score = -d2 * (s.Vis > 0.5f ? 0.8f : 1f); candG.Add(s);
                candL.Add(s);
            }
            // ground: per-kind cap, then total cap; glow: total cap weighted by importance
            PickGround(q, gTot, offG); PickGlow(glTot, offL);
            Knee();
            foreach (Src s in srcs)
            {
                if (s.Ground != null) { s.Vis = Mathf.MoveTowards(s.Vis, s.Pick ? 1f : 0f, dt / 0.5f); Fade(s.Ground, s.GC, s.K.gAlpha * s.Vis * s.Knee * BossGroundMul(s) * (1f + D.pulseGround * s.Pulse) * (q == AtmosphereQuality.Level.Low ? 1f : 1f + 0.7f * (s.Lvl - 1f))); }
                if (s.Glow != null) { s.GVis = Mathf.MoveTowards(s.GVis, s.PickGlow ? 1f : 0f, dt / 0.5f); Fade(s.Glow, s.LC, s.K.glAlpha * s.GVis * s.Lvl * (1f + D.pulseGlow * s.Pulse) * (D.engagedMode ? Mathf.Lerp(1f, D.bossGlow, BossK) : 1f)); }
            }
            Feet(q, cc, vw, vh, dt);
            PlayerLight(cc, dt);
            if (t >= nextResp) { nextResp = t + 0.066f; Response(q, cc, vw, vh); }
            MapAtmosphereStats.Stop(mark);
        }

        readonly List<Src> tmp = new List<Src>(), candG = new List<Src>(), candL = new List<Src>(), picked = new List<Src>();
        static void Fade(SpriteRenderer r, Color c, float a) { bool on = a > 0.003f; if (r.enabled != on) r.enabled = on; if (on) r.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(a)); }

        void PickGround(AtmosphereQuality.Level q, int total, bool off)
        {
            if (off) return;
            picked.Clear();
            foreach (var k in D.kinds)
            {
                int cap = q == AtmosphereQuality.Level.High ? k.capH : q == AtmosphereQuality.Level.Medium ? k.capM : k.capL;
                tmp.Clear(); foreach (Src s in candG) if (s.K == k && s.Ground != null) tmp.Add(s);
                tmp.Sort(ScoreCmp);
                for (int i = 0; i < tmp.Count && i < cap; i++) picked.Add(tmp[i]);
            }
            picked.Sort(ScoreCmp);
            for (int i = 0; i < picked.Count && i < total; i++) picked[i].Pick = true;
        }

        /// <summary>Stacking protection (spec P2.3): where picked ground lights overlap, the summed lift is soft-kneed (above kneeStart the excess counts kneeSlope) by scaling each source by knee(total) / total at its own centre.</summary>
        float BossGroundMul(Src s)
        {
            if (BossK <= 0f || !(D.engagedMode || (D.bossRadius > 0f && (s.Foot - BossPos).sqrMagnitude < D.bossRadius * D.bossRadius))) return 1f;
            LastBossGround = Mathf.Lerp(1f, D.bossGround, BossK); LastBossGroundSet = true; return LastBossGround;
        }

        void Knee()
        {
            foreach (Src a in srcs) a.Knee = 1f;
            picked.Clear(); foreach (Src a in srcs) if (a.Pick && a.Ground != null) picked.Add(a);
            if (picked.Count < 2) return;
            foreach (Src a in picked)
            {
                float tot = 0f;
                foreach (Src b in picked) { float d = (a.Foot - b.Foot).magnitude / b.R; if (d < 1f) tot += b.K.kneeLum * (1f - d) * (1f - d) * b.Lvl * b.Vis; }
                if (tot > D.kneeStart) a.Knee = (D.kneeStart + (tot - D.kneeStart) * D.kneeSlope) / tot;
            }
        }

        void PickGlow(int total, bool off)
        {
            if (off) return;
            picked.Clear(); foreach (Src s in candL) if (s.Glow != null) { s.Score = -(s.Foot - (Vector2)cam.transform.position).sqrMagnitude / Mathf.Max(0.05f, s.K.weight) * (s.GVis > 0.5f ? 0.8f : 1f); picked.Add(s); }
            picked.Sort(ScoreCmp);
            for (int i = 0; i < picked.Count && i < total; i++) picked[i].PickGlow = true;
        }
        static readonly System.Comparison<Src> ScoreCmp = (a, b) => b.Score.CompareTo(a.Score);

        void Feet(AtmosphereQuality.Level q, Vector2 cc, float vw, float vh, float dt)
        {
            int cap = q == AtmosphereQuality.Level.High ? D.footCapH : q == AtmosphereQuality.Level.Medium ? D.footCapM : D.footCapL;
            bool off = MapAtmosphereDebug.LayerOff("dg-feet");
            fcand.Clear();
            foreach (Foot f in feet)
            {
                f.Pick = false;
                if (!off && Mathf.Abs(f.Pos.x - cc.x) < vw + 30f && Mathf.Abs(f.Pos.y - cc.y) < vh + 30f) { f.Score = -(f.Pos - cc).sqrMagnitude * (f.Vis > 0.5f ? 0.8f : 1f); fcand.Add(f); }
            }
            fcand.Sort((a, b) => b.Score.CompareTo(a.Score));
            for (int i = 0; i < fcand.Count && i < cap; i++) fcand[i].Pick = true;
            foreach (Foot f in feet)
            {
                if (f.Vis <= 0f && !f.Pick) continue;
                f.Vis = Mathf.MoveTowards(f.Vis, f.Pick ? 1f : 0f, dt / 0.5f);
                Color c = f.Sr.color; f.Sr.color = new Color(c.r, c.g, c.b, f.F.alpha * f.Vis); bool on = f.Vis > 0.003f; if (f.Sr.enabled != on) f.Sr.enabled = on;
            }
        }
        readonly List<Foot> fcand = new List<Foot>();

        // Player Light near a town / dungeon portal (Frostfang spec 6): portal objects are found once, a few frames after the map is built
        Vector2[] portalPts; int portalTry;
        float PortalFactor(Vector2 p)
        {
            if (portalPts == null && portalTry++ > 5)
            {
                var l = new List<Vector2>();
                foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("PortalLight_")) l.Add(t.position);
                portalPts = l.ToArray();
            }
            if (portalPts == null) return 1f;
            float r2 = D.pPortalR * D.pPortalR;
            foreach (Vector2 q in portalPts) if ((q - p).sqrMagnitude < r2) return D.pPortal;
            return 1f;
        }

        void PlayerLight(Vector2 cc, float dt)
        {
            if (player == null) return;
            HeroController hero = LocalPlayer.Hero;
            bool on = hero != null && !hero.IsDead && !MapAtmosphereDebug.NoPlayerLight && !MapAtmosphereDebug.LayerOff("dg-player");
            float want = 0f;
            if (on)
            {
                Vector2 p = hero.transform.position; float f = Mathf.InverseLerp(D.pLo, D.pHi, MapDungeonLights.Contribution(p));
                want = Mathf.Lerp(1f, D.pMin, f);
                if (D.pPortalR > 0f) want = Mathf.Min(want, PortalFactor(p));
                player.transform.position = new Vector3(p.x, p.y + 1f, 0f);
            }
            float rate = want < playerVis ? (1f - D.pMin) / D.pDown : (1f - D.pMin) / D.pUp;   // 0.55 s down / 0.80 s up over the full range
            playerVis = Mathf.MoveTowards(playerVis, want, rate * dt);
            if (!on && playerVis < 0.003f) { if (player.enabled) player.enabled = false; return; }
            if (!player.enabled) player.enabled = true;
            player.color = new Color(playerTint.r, playerTint.g, playerTint.b, D.pAlpha * (D.pMinCombine ? Mathf.Min(playerVis, Mathf.Lerp(1f, D.pBoss, BossK)) : playerVis * Mathf.Lerp(1f, D.pBoss, BossK)));
        }

        void Response(AtmosphereQuality.Level q, Vector2 cc, float vw, float vh)
        {
            int maxSrc = q == AtmosphereQuality.Level.High ? 2 : q == AtmosphereQuality.Level.Medium ? 1 : 0;
            bool off = maxSrc == 0 || MapAtmosphereDebug.LayerOff("dg-response"), directional = q == AtmosphereQuality.Level.High;
            foreach (Resp r in resp)
            {
                if (r.Sr == null) continue;
                bool view = Mathf.Abs(r.Pos.x - cc.x) < vw + 25f && Mathf.Abs(r.Pos.y - cc.y) < vh + 40f;
                if (!view && r.Last <= 0f) continue;
                float s1 = 0f, s2 = 0f, dir = 0f; Color c1 = Color.white, c2 = Color.white; Vector2 mid = r.Pos + Vector2.up * r.H * 0.25f;
                if (view && !off)
                    foreach (Src s in r.Near)
                    {
                        float d = (mid - s.Foot).magnitude / s.R; if (d >= 1f) continue;
                        float v = s.K.propStrength * (1f - d) * (1f - d) * s.Lvl * s.Vis;
                        if (v > s1) { s2 = s1; c2 = c1; s1 = v; c1 = s.LC; dir = Mathf.Clamp((s.Foot.x - r.Pos.x) / Mathf.Max(8f, (s.Foot - r.Pos).magnitude), -1f, 1f); }
                        else if (v > s2) { s2 = v; c2 = s.LC; }
                    }
                float tot = Mathf.Min(D.respClamp, s1 + (maxSrc > 1 ? s2 : 0f));
                if (Mathf.Abs(tot - Mathf.Max(0f, r.Last)) < 0.006f && Mathf.Abs(dir - r.LastDir) < 0.05f && !(tot == 0f && r.Last > 0f)) continue;
                Color col = tot > 0f ? Color.Lerp(c1, c2, maxSrc > 1 && s1 + s2 > 0f ? s2 / (s1 + s2) : 0f) : Color.white;
                r.Sr.GetPropertyBlock(mpb);
                mpb.SetColor(WarmCol, col); mpb.SetFloat(WarmStr, tot); mpb.SetFloat(WarmBright, 1.0f); mpb.SetFloat(SwayH, Mathf.Max(0.1f, r.Sr.sprite.bounds.size.y));
                mpb.SetFloat(WarmHalfW, directional ? Mathf.Max(0.1f, r.HalfW) : 0f); mpb.SetFloat(WarmDir, dir);
                r.Sr.SetPropertyBlock(mpb);
                r.Last = tot > 0f ? tot : -1f; r.LastDir = dir;
            }
        }
    }
}
