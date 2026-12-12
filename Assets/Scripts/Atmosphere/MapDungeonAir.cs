using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// D3 "Living Cavern" of a dungeon (Rootburrow B2): cave dust, mushroom spores and crystal energy motes (pooled sprites, reused Galecrest mote masks), local mist at wall feet and in
    /// dark crevices (reused Frost Hollow cold-mist masks), and the Magical Pulse (a rare, unsynced breath of one orb / large crystal: ground light x1.08, glow x1.12, a few extra motes; never
    /// a ring on the floor). Everything y-sorts like a prop (under the unit it is in front of), never touches grade or ground light, and eases back in heavy fights (mist 65 %, motes 75 %).
    /// Quality caps per kind. Dev: `--atm-off dg-air,dg-mist,dg-pulse` (each part alone), `--atm-pulse-at S` forces the first pulse.
    /// </summary>
    public sealed class MapDungeonAir : MonoBehaviour
    {
        const float U = 0.3f;
        sealed class P { public SpriteRenderer Sr; public MapAtmosphereConfig.AirKind K; public bool Live; public Vector2 Pos, Vel; public float Age, Life, Size, A, Phase, Period, Amp, X0; public MapDungeonLights.Src Src; public bool Boost; public Color Tint; public float Rot, RotSpeed; }
        sealed class M { public SpriteRenderer Sr; public MapAtmosphereConfig.AirKind K; public Vector2 Anchor; public float Vis, W, H, Phase, Period, Drift; public bool Want; }
        sealed class Anchor { public Vector2 Pos; public bool Crevice; }

        MapAtmosphereConfig.Dungeon D; Camera cam; readonly List<P> parts = new List<P>(); readonly List<M> mists = new List<M>(); readonly List<Anchor> anchors = new List<Anchor>(); readonly List<Material> mats = new List<Material>();
        MapAtmosphereConfig.AirKind dust, spore, energy, mistWall, mistCrev; float combat = 0f, nextPulse, pulseT0, pulseDur, mistTick; MapDungeonLights.Src pulseSrc, lastPulse;
        readonly List<MapDungeonLights.Src> pool = new List<MapDungeonLights.Src>();

        public static void Create(Transform parent, MapAtmosphereConfig cfg, Transform mapRoot)
        {
            if (cfg.dungeon == null || cfg.dungeon.air == null || cfg.dungeon.air.Length == 0 || !MapDungeonLights.Active) return;
            var go = new GameObject("DungeonAir"); go.transform.SetParent(parent, false);
            var a = go.AddComponent<MapDungeonAir>(); a.D = cfg.dungeon; a.Build(go.transform, mapRoot);
        }

        Material Mat(MapAtmosphereConfig.AirKind k)
        {
            Shader sh = Resources.Load<Shader>("Shaders/SpriteScreen"); if (sh == null) return null;
            var m = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            m.SetFloat("_Mode", k.add ? 0f : 1f);
            m.SetInt("_SrcBlend", (int)(k.add ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.SrcAlpha));
            m.SetInt("_DstBlend", (int)(k.add ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_Intensity", k.gain); m.SetFloat("_Gamma", k.gamma); mats.Add(m); return m;
        }

        void Build(Transform root, Transform mapRoot)
        {
            foreach (var k in D.air) { if (k.name == "dust") dust = k; else if (k.name == "spore") spore = k; else if (k.name == "energy") energy = k; else if (k.name == "mistWall") mistWall = k; else if (k.name == "mistCrevice") mistCrev = k; }
            Sprite Soft(MapAtmosphereConfig.AirKind k) { Texture2D t = k == null || string.IsNullOrEmpty(k.tex) ? null : SpriteSheet.TryLoad(k.tex); if (t == null) return null; Sprite sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * 0.5f, t.width); madeSprites.Add(sp); return sp; }
            foreach (var k in new[] { dust, spore, energy })
            {
                Sprite sp = Soft(k); Material mt = k == null ? null : Mat(k); if (sp == null || mt == null) continue;
                for (int i = 0; i < k.countH + (k.name == (string.IsNullOrEmpty(D.pulseKind) ? "energy" : D.pulseKind) ? D.pulseMotes + 1 : 0); i++) { var p = new P { K = k, Phase = Random.value * 6.2832f }; p.Sr = ProceduralSprites.Child(root, "dg-air", sp); p.Sr.sharedMaterial = mt; p.Sr.enabled = false; parts.Add(p); }
            }
            foreach (var k in new[] { mistWall, mistCrev })
            {
                Sprite sp = Soft(k); Material mt = k == null ? null : Mat(k); if (sp == null || mt == null) continue;
                int n = k == mistWall ? D.mistWallH : D.mistCreviceH;
                for (int i = 0; i < n; i++) { var m = new M { K = k }; m.Sr = ProceduralSprites.Child(root, "dg-mist", sp); m.Sr.sharedMaterial = mt; m.Sr.sortingOrder = GameConfig.GroundOrder + 9; m.Sr.enabled = false; mists.Add(m); }
            }
            // mist anchors: feet of big walls / root clusters (wall foot), dark hollows between boulders (crevice); never near chests, stairs, seals
            var avoid = new List<Vector2>(); var feet = new List<Vector2>();
            foreach (SpriteRenderer pr in mapRoot.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (pr.sprite == null || pr.transform.parent != mapRoot) continue;
                string n = pr.name; Vector2 f = pr.transform.position; if (pr.sortingOrder > GameConfig.GroundOrder + 100) feet.Add(f);
                if (n.StartsWith("rbChest") || n.StartsWith("rbStairs") || n == "rbRuneSeal") avoid.Add(f);
                else if (n == "rbCaveWall" || n == "rbCaveWallB" || n == "rbHangingRoots") anchors.Add(new Anchor { Pos = f + Vector2.down * 2f });
                else if (n == "rbCaveBoulder" || n == "rbStoneCluster") anchors.Add(new Anchor { Pos = f + Vector2.down * 1f, Crevice = true });
            }
            // mist only where nothing stands in front of it (a prop just south of the anchor would hide the whole cluster behind its sprite)
            if (D.mistPoints != null && D.mistPoints.Length >= 2) { anchors.Clear(); for (int i = 0; i + 1 < D.mistPoints.Length; i += 2) anchors.Add(new Anchor { Pos = new Vector2(D.mistPoints[i], GameConfig.MapH - D.mistPoints[i + 1]) }); }
            else
            anchors.RemoveAll(a => { foreach (Vector2 v in feet) if (Mathf.Abs(v.x - a.Pos.x) < 36f && v.y < a.Pos.y - 1f && v.y > a.Pos.y - 34f) return true; return false; });
            anchors.RemoveAll(a => { foreach (Vector2 v in avoid) if ((a.Pos - v).magnitude < 40f) return true; return false; });
            nextPulse = Time.time + Random.Range(D.pulseMin * 0.5f, D.pulseMax * 0.5f);
            float force = MapAtmosphereDebug.PulseAt; if (force >= 0f) nextPulse = Time.time + force;
            if (!ReleaseBuild.IsRelease) Debug.Log("[atm] dungeon air: particles " + parts.Count + ", mist slots " + mists.Count + ", anchors " + anchors.Count);
        }

        readonly List<Sprite> madeSprites = new List<Sprite>();
        void OnDestroy() { MapDungeonLights.BossK = 0f; foreach (Sprite sp in madeSprites) if (sp != null) Destroy(sp); foreach (Material m in mats) if (m != null) Destroy(m); }

        static float Rnd(float a, float b) { return Random.Range(a, b); }

        void LateUpdate()
        {
            var mark = MapAtmosphereStats.Start();
            if (cam == null) cam = Camera.main; if (cam == null) { MapAtmosphereStats.Stop(mark); return; }
            float t = Time.time, dt = Time.deltaTime, vh = cam.orthographicSize, vw = vh * cam.aspect; Vector2 cc = cam.transform.position;
            AtmosphereQuality.Level q = AtmosphereQuality.Current;
            BossRoom(dt);
            SelfCheck();
            // heavy fight: 5+ monsters within 100 units of the hero -> mist x0.65, motes x0.75 (eased 0.45 s)
            float heavy = 0f; HeroController hero = LocalPlayer.Hero;
            if (hero != null) { int n = 0; var all = Monster.All; for (int i = 0; i < all.Count; i++) { Monster m = all[i]; if (m != null && m.isActiveAndEnabled && ((Vector2)m.transform.position - (Vector2)hero.transform.position).sqrMagnitude < 10000f) n++; } heavy = n >= 5 ? 1f : 0f; }
            if (MapAtmosphereDebug.ForceCombat) heavy = 1f;
            if (MapAtmosphereDebug.LayerOff("dg-combat")) heavy = 0f;   // A/B of the combat protection
            if ((heavy > 0.5f) != combatOn) { combatOn = heavy > 0.5f; if (!ReleaseBuild.IsRelease) Debug.Log("[atm] dungeon combat protection " + (combatOn ? "ON" : "OFF")); }
            combat = Mathf.MoveTowards(combat, heavy, dt / Mathf.Max(0.05f, D.combatSec));
            bool offAir = MapAtmosphereDebug.LayerOff("dg-air"), offMist = MapAtmosphereDebug.LayerOff("dg-mist"), offPulse = MapAtmosphereDebug.LayerOff("dg-pulse");
            Pulse(q, t, cc, vw, vh, offPulse);
            if (!offAir) Particles(q, t, dt, cc, vw, vh); else foreach (P p in parts) if (p.Sr.enabled) { p.Sr.enabled = false; p.Live = false; }
            if (!offMist) Mist(q, t, dt, cc, vw, vh); else foreach (M m in mists) if (m.Sr.enabled) m.Sr.enabled = false;
            MapAtmosphereStats.Stop(mark);
        }

        int Cap(MapAtmosphereConfig.AirKind k, AtmosphereQuality.Level q) { return q == AtmosphereQuality.Level.High ? k.countH : q == AtmosphereQuality.Level.Medium ? k.countM : k.countL; }

        void Particles(AtmosphereQuality.Level q, float t, float dt, Vector2 cc, float vw, float vh)
        {
            float air = Mathf.Lerp(1f, D.combatAir, combat);
            float bk = MapDungeonLights.BossK;
            int dustN = Mathf.RoundToInt(Cap(dust, q) * air * Mathf.Lerp(1f, dust.engMul, bk)), sporeN = Mathf.RoundToInt(Cap(spore, q) * air * Mathf.Lerp(1f, spore.engMul, bk)), enN = Mathf.RoundToInt(Cap(energy, q) * air * Mathf.Lerp(1f, energy.engMul, bk));
            LastAirFactor = air; LastDustFactor = Mathf.Lerp(1f, dust.engMul, bk);
            int di = 0, si = 0, ei = 0; bool pulsing = pulseSrc != null;
            foreach (P p in parts)
            {
                bool isDust = p.K == dust, isSpore = p.K == spore;
                int idx = isDust ? di++ : isSpore ? si++ : ei++; int cap = isDust ? dustN : isSpore ? sporeN : enN;
                bool extra = p.K.name == pulseKindName && idx >= Cap(p.K, q);      // pulse motes: the pool slots after the normal ones
                if (p.Live)
                {
                    p.Age += dt; float u = p.Age / p.Life;
                    if (u >= 1f || (!extra && idx >= cap)) { p.Live = false; p.Sr.enabled = false; continue; }
                    float sp = p.Boost ? 1.25f : 1f;
                    p.Pos += p.Vel * dt * sp; Vector2 w = new Vector2(Mathf.Sin(p.Age * 6.2832f / p.Period + p.Phase) * p.Amp, 0f);
                    float fi = Mathf.Clamp01(u / Mathf.Max(0.01f, p.K.fadeIn)), fo = Mathf.Clamp01((1f - u) / Mathf.Max(0.01f, p.K.fadeOut));
                    Vector3 pos = new Vector3(p.Pos.x + w.x, p.Pos.y, 0f);
                    bool inView = Mathf.Abs(pos.x - cc.x) < vw + 10f && Mathf.Abs(pos.y - cc.y) < vh + 10f;
                    p.Sr.transform.position = pos; p.Sr.sortingOrder = GameConfig.OrderBase(pos.y) + 9;
                    if (p.RotSpeed != 0f) { p.Rot += p.RotSpeed * dt; p.Sr.transform.rotation = Quaternion.Euler(0f, 0f, p.Rot); }
                    p.Sr.color = new Color(p.Tint.r, p.Tint.g, p.Tint.b, p.A * fi * fo); p.Sr.enabled = inView;
                    continue;
                }
                if (extra) { if (!pulsing || pulseSpawn <= 0) continue; if (Spawn(p, q, cc, vw, vh, true)) pulseSpawn--; continue; }
                if (idx < cap && (Random.value < dt * 2.5f)) Spawn(p, q, cc, vw, vh, false);   // staggered respawn so the pool never pops in all at once
            }
        }
        string pulseKindName { get { return string.IsNullOrEmpty(D.pulseKind) ? "energy" : D.pulseKind; } }
        public static float LastAirFactor = 1f, LastMistFactor = 1f, LastDustFactor = 1f;
        int pulseSpawn; bool combatOn; float bossTick; bool bossAlive;

        /// <summary>Boss room (B3): while the hero is within the arena of the map boss, ground light x0.85 (MapDungeonLights), dust / spores x0.60, no mist inside the arena, no pulse within 3 tiles of the boss.</summary>
        Monster bossMon;
        void BossRoom(float dt)
        {
            if (D.bossRadius <= 0f && !D.engagedMode) return;
            if (Time.time >= bossTick || (bossMon != null && !bossMon.isActiveAndEnabled))
            {
                bossTick = Time.time + 0.5f; bossAlive = false; bossMon = null; var all = Monster.All;
                for (int i = 0; i < all.Count; i++) { Monster m = all[i]; if (m != null && m.isActiveAndEnabled && m.IsBossUnit) { bossMon = m; MapDungeonLights.BossPos = m.transform.position; bossAlive = true; break; } }
            }
            HeroController hero = LocalPlayer.Hero; float want;
            if (D.engagedMode) want = bossMon != null && bossMon.IsEngaged ? 1f : 0f;           // Thornheart: the profile starts the moment the boss engages
            else want = bossAlive && hero != null && ((Vector2)hero.transform.position - MapDungeonLights.BossPos).magnitude < D.bossRadius * 1.15f ? 1f : 0f;
            if (MapAtmosphereDebug.ForceBoss) want = 1f;
            float sec = D.engagedMode ? (want > MapDungeonLights.BossK ? D.engIn : D.engOut) : 0.5f;
            MapDungeonLights.BossK = Mathf.MoveTowards(MapDungeonLights.BossK, want, dt / Mathf.Max(0.05f, sec));
        }

        /// <summary>Dev assertions (P2 of review 04): at full combat protection the mist factor must be combatMist and the air factor combatAir; at full boss profile the ground factor must be bossGround
        /// and the dust factor its engMul. Each state is checked once and logged: `[atm] ASSERT ... OK / FAIL`. Force the states with `--atm-force-combat` / `--atm-force-boss`.</summary>
        void SelfCheck()
        {
            if (ReleaseBuild.IsRelease) return;
            if (combat >= 0.999f && !checkedCombat) { checkedCombat = true; bool ok = Mathf.Abs(LastMistFactor - D.combatMist) < 0.005f && Mathf.Abs(LastAirFactor - D.combatAir) < 0.005f; Debug.Log("[atm] ASSERT combat protection " + (ok ? "OK" : "FAIL") + ": mist x" + LastMistFactor.ToString("0.000") + " (want " + D.combatMist + "), particles x" + LastAirFactor.ToString("0.000") + " (want " + D.combatAir + ")"); }
            if (combat <= 0.001f) checkedCombat = false;
            float bk = MapDungeonLights.BossK;
            if (bk >= 0.999f && !checkedBoss && MapDungeonLights.LastBossGroundSet)
            {
                checkedBoss = true; bool ok = Mathf.Abs(MapDungeonLights.LastBossGround - D.bossGround) < 0.005f && Mathf.Abs(LastDustFactor - (dust != null ? dust.engMul : 1f)) < 0.005f;
                Debug.Log("[atm] ASSERT boss profile " + (ok ? "OK" : "FAIL") + ": ground x" + MapDungeonLights.LastBossGround.ToString("0.000") + " (want " + D.bossGround + "), dust x" + LastDustFactor.ToString("0.000") + " (want " + (dust != null ? dust.engMul : 1f) + ")");
            }
            if (bk <= 0.001f) checkedBoss = false;
        }
        bool checkedCombat, checkedBoss;
        readonly Dictionary<MapAtmosphereConfig.AirKind, Color> tints = new Dictionary<MapAtmosphereConfig.AirKind, Color>();
        Color TintOf(MapAtmosphereConfig.AirKind k) { Color c; if (!tints.TryGetValue(k, out c)) { ColorUtility.TryParseHtmlString(k.tint, out c); tints[k] = c; } return c; }

        /// <summary>Starts a particle of its kind: dust anywhere in view, spores around a mushroom cluster (25-55 px), energy motes just off an amethyst / rune orb / rose surface (5-25 px).</summary>
        bool Spawn(P p, AtmosphereQuality.Level q, Vector2 cc, float vw, float vh, bool boost)
        {
            MapAtmosphereConfig.AirKind k = p.K; Vector2 pos; Color tint = TintOf(k); MapDungeonLights.Src src = null;
            bool hi = q == AtmosphereQuality.Level.High;   // the D4.1 look (bigger pollen / leaves, slower leaves) is High only: Medium and Low keep the old numbers
            float life = Rnd(k.lifeMin, k.lifeMax), speed = Rnd(hi && k.hSpeedMax > 0f ? k.hSpeedMin : k.speedMin, hi && k.hSpeedMax > 0f ? k.hSpeedMax : k.speedMax) * U, sideways = Rnd(-k.drift, k.drift) * U / life;
            Vector2 vel;
            if (k == dust)
            {
                pos = new Vector2(cc.x + Rnd(-vw, vw), cc.y + Rnd(-vh, vh));
                for (int tries = 0; k.rim && tries < 8 && InArena(pos); tries++) pos = new Vector2(cc.x + Rnd(-vw, vw), cc.y + Rnd(-vh, vh));   // pollen: flowers and roots at the rim, not the clean arena centre
                if (k.rim && InArena(pos)) return false;
                float a = Rnd(0f, 6.2832f); vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.6f) * speed;
            }
            else
            {
                src = boost ? pulseSrc : PickSource(k == spore, cc, vw, vh); if (src == null) return false;
                float h = src.H; float a = Rnd(0f, 6.2832f), r = Rnd(k.spawnMin, k.spawnMax) * U + (k == energy ? h * 0.22f : 0f);
                pos = src.Foot + new Vector2(Mathf.Cos(a) * r, h * (k == energy ? 0.4f : 0.15f) + Mathf.Sin(a) * r * 0.6f) + (k.fall ? Vector2.up * 12f : Vector2.zero);
                vel = new Vector2(sideways, k.fall ? -speed : speed); if (k == energy && !k.fall) tint = src.LC;
            }
            p.Live = true; p.Age = 0f; p.Life = life; p.Pos = pos; p.Vel = vel; p.A = hi && k.hAlphaMax > 0f ? Rnd(k.hAlphaMin, k.hAlphaMax) : Rnd(k.alphaMin, k.alphaMax);
            p.Rot = Rnd(0f, 360f); p.RotSpeed = hi && k.rotMax > 0f ? Rnd(k.rotMin, k.rotMax) * (Random.value < 0.5f ? -1f : 1f) : 0f; p.Tint = tint; p.Boost = boost; p.Src = src;
            p.Period = Rnd(k.wobPerMin, k.wobPerMax); p.Amp = k.wobble * U * Rnd(0.5f, 1f); p.Phase = Rnd(0f, 6.2832f);
            float size = (hi && k.bigShare > 0f && Random.value < k.bigShare ? Rnd(k.bigMin, k.bigMax) : hi && k.hSizeMax > 0f ? Rnd(k.hSizeMin, k.hSizeMax) : Rnd(k.sizeMin, k.sizeMax)) * U; p.Sr.transform.localScale = new Vector3(size, size, 1f); p.Sr.transform.position = pos; p.Sr.enabled = false;
            return true;
        }

        MapDungeonLights.Src PickSource(bool mushrooms, Vector2 cc, float vw, float vh)
        {
            var all = MapDungeonLights.Sources; if (all == null) return null; pool.Clear(); float wsum = 0f;
            foreach (var s in all)
            {
                if (Mathf.Abs(s.Foot.x - cc.x) > vw || Mathf.Abs(s.Foot.y - cc.y) > vh) continue;
                float w = mushrooms ? s.K.sporeW : s.K.energyW;
                if (w > 0f) { pool.Add(s); wsum += w; }
            }
            if (pool.Count == 0) return null;
            float r = Rnd(0f, 1f) * wsum, acc = 0f;
            foreach (var s in pool) { acc += mushrooms ? s.K.sporeW : s.K.energyW; if (r <= acc) return s; }
            return pool[pool.Count - 1];
        }

        bool InArena(Vector2 world) { if (D.arenaRX <= 0f) return false; float dx = (world.x - D.arenaX) / D.arenaRX, dy = ((GameConfig.MapH - world.y) - D.arenaY) / D.arenaRY; return dx * dx + dy * dy < 1f; }

        void Pulse(AtmosphereQuality.Level q, float t, Vector2 cc, float vw, float vh, bool off)
        {
            var all = MapDungeonLights.Sources; if (all == null) return;
            if (off || q == AtmosphereQuality.Level.Low) { if (pulseSrc != null) { pulseSrc.Pulse = 0f; pulseSrc = null; } return; }
            if (pulseSrc == null)
            {
                if (t < nextPulse || (D.engagedMode && MapDungeonLights.BossK > 0.05f)) return;
                pool.Clear(); foreach (var s in all) if (s.K.pulse && s != lastPulse && s.Vis > 0.5f && !(D.bossRadius > 0f && bossAlive && (s.Foot - MapDungeonLights.BossPos).magnitude < D.pulseExclude) && Mathf.Abs(s.Foot.x - cc.x) < vw * 0.8f && Mathf.Abs(s.Foot.y - cc.y) < vh * 0.8f) pool.Add(s);
                if (pool.Count == 0) { nextPulse = t + 3f; return; }
                pulseSrc = pool[Random.Range(0, pool.Count)]; pulseT0 = t; pulseDur = Rnd(D.pulseDurMin, D.pulseDurMax); pulseSpawn = Mathf.RoundToInt(Rnd(D.pulseMotes - 1f, D.pulseMotes + 1f) * (q == AtmosphereQuality.Level.Medium ? 0.5f : 1f));
                return;
            }
            if (D.engagedMode ? MapDungeonLights.BossK > 0.3f : D.bossRadius > 0f && bossAlive && MapDungeonLights.BossK > 0.5f && (pulseSrc.Foot - MapDungeonLights.BossPos).magnitude < D.pulseExclude) { pulseSrc.Pulse = 0f; lastPulse = pulseSrc; pulseSrc = null; nextPulse = t + Rnd(D.pulseMin, D.pulseMax); return; }
            float e = Mathf.Clamp01(Mathf.Min((t - pulseT0) / D.pulseIn, (pulseT0 + pulseDur - t) / D.pulseOut));
            pulseSrc.Pulse = e;
            if (t > pulseT0 + pulseDur) { pulseSrc.Pulse = 0f; lastPulse = pulseSrc; pulseSrc = null; pulseSpawn = 0; nextPulse = t + Rnd(D.pulseMin, D.pulseMax); }
        }

        void Mist(AtmosphereQuality.Level q, float t, float dt, Vector2 cc, float vw, float vh)
        {
            float cf = Mathf.Lerp(1f, D.combatMist, combat); LastMistFactor = cf;
            if (t >= mistTick)
            {
                mistTick = t + 0.4f; HeroController hero = LocalPlayer.Hero; Vector2 hp = hero != null ? (Vector2)hero.transform.position : cc;
                int wallN = q == AtmosphereQuality.Level.High ? D.mistWallH : q == AtmosphereQuality.Level.Medium ? D.mistWallM : D.mistWallL, crevN = q == AtmosphereQuality.Level.High ? D.mistCreviceH : q == AtmosphereQuality.Level.Medium ? D.mistCreviceM : D.mistCreviceL;
                chosen.Clear(); Choose(false, wallN, cc, vw, vh, hp); Choose(true, crevN, cc, vw, vh, hp);
                foreach (M m in mists) { m.Want = false; foreach (Anchor a in chosen) if (a.Pos == m.Anchor && ((a.Crevice) == (m.K == mistCrev))) { m.Want = true; break; } }
                foreach (Anchor a in chosen)
                {
                    bool taken = false; foreach (M m in mists) if (m.Want && m.Anchor == a.Pos) taken = true; if (taken) continue;
                    foreach (M m in mists)
                        if (!m.Want && m.Vis <= 0.02f && (m.K == mistCrev) == a.Crevice)
                        {
                            m.Anchor = a.Pos; m.Want = true; m.W = Rnd(m.K.wMin, m.K.wMax) * U; m.H = Rnd(m.K.hMin, m.K.hMax) * U; m.Phase = Rnd(0f, 6.2832f); m.Period = Rnd(m.K.perMin, m.K.perMax); m.Drift = Rnd(0.5f, 1f); m.Sr.transform.localScale = new Vector3(m.W, m.H, 1f); m.Sr.sortingOrder = GameConfig.OrderBase(a.Pos.y) + 10; break;   // y-sorted at the wall foot: in front of its own wall, behind anything lower on screen
                        }
                }
            }
            foreach (M m in mists)
            {
                m.Vis = Mathf.MoveTowards(m.Vis, m.Want ? 1f : 0f, dt / 1.0f);
                if (m.Vis <= 0.003f) { if (m.Sr.enabled) m.Sr.enabled = false; continue; }
                float br = 1f + m.K.breath * Mathf.Sin(t * 6.2832f / m.Period + m.Phase);
                float a = Mathf.Lerp(m.K.alphaMin, m.K.alphaMax, 0.5f + 0.5f * Mathf.Sin(m.Phase)) * m.Vis * br * cf * Mathf.Lerp(1f, m.K.engMul, MapDungeonLights.BossK);
                float dx = Mathf.Sin(t * 6.2832f / (m.Period * 2f) + m.Phase) * m.K.speedMax * U * m.Period * 0.16f * m.Drift;   // slow sideways drift (speed px/s x period)
                m.Sr.transform.position = new Vector3(m.Anchor.x + dx, m.Anchor.y + m.H * 0.15f, 0f);
                Color c = TintOf(m.K); m.Sr.color = new Color(c.r, c.g, c.b, a); if (!m.Sr.enabled) m.Sr.enabled = true;
            }
        }
        readonly List<Anchor> chosen = new List<Anchor>(), cand = new List<Anchor>();

        void Choose(bool crevice, int n, Vector2 cc, float vw, float vh, Vector2 hero)
        {
            if (n <= 0) return; cand.Clear();
            foreach (Anchor a in anchors) if (a.Crevice == crevice && Mathf.Abs(a.Pos.x - cc.x) < vw + 15f && Mathf.Abs(a.Pos.y - cc.y) < vh + 15f && (a.Pos - hero).magnitude > 22f && !(D.bossRadius > 0f && bossAlive && (a.Pos - MapDungeonLights.BossPos).magnitude < D.bossRadius)) cand.Add(a);
            cand.Sort((x, y) => ((x.Pos - cc).sqrMagnitude * (IsChosen(x) ? 0.7f : 1f)).CompareTo((y.Pos - cc).sqrMagnitude * (IsChosen(y) ? 0.7f : 1f)));
            int got = 0;
            foreach (Anchor a in cand)
            {
                bool ok = true; foreach (Anchor c in chosen) if ((c.Pos - a.Pos).magnitude < 70f) { ok = false; break; }
                if (!ok) continue; chosen.Add(a); if (++got >= n) break;
            }
        }
        bool IsChosen(Anchor a) { foreach (M m in mists) if (m.Want && m.Anchor == a.Pos) return true; return false; }
    }
}
