using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sweet Citadel render-only decor and wind sway (living world plan 2.3-2.4).
    /// Decor (bushes, flowers, crumbs, the tea rug, teapot / cups / cake stand on the table) comes from SweetCitadelPropData.Decor at sub-tile positions:
    /// low walk-through pieces lie under every unit (rule 3, GroundOrder + 4); pieces with SortY share the y-sort line of what they stand on (+ Layer), so the
    /// tea set draws as one group with the table while each chair keeps its own line. Then every scp* plant / candy (MapScenery props and decor alike) is
    /// redrawn as a bending strip mesh with the Beach 1 SunshoreSway shader and the shared gust (SharedWindGust): foot fixed, per-plant phase.
    /// H = 35.65 units (the hero). Missing shader: everything stays a plain sprite.
    /// </summary>
    public static class SweetCitadelDecor
    {
        const float H = SweetCitadelAmbience.HeroH;

        /// <summary>Sway of one kind: top swing range (units, or degrees when Deg), period range (s), bend start (uv.y), gust share.</summary>
        struct Sway { public float A0, A1, P0, P1, Pivot, Gust; public bool Deg; }

        /// <summary>Plan 2.3 / 2.4 numbers by prop name; false = does not sway (lamps, rocks, jars, the tea set).</summary>
        static bool SwayOf(string type, out Sway s)
        {
            s = new Sway { Pivot = 0.15f, Gust = 1f };
            if (type.Contains("CottonTreeLarge")) { s.A0 = 0.035f * H; s.A1 = 0.065f * H; s.P0 = 4.5f; s.P1 = 6.5f; return true; }   // heavy, slow crown
            if (type.Contains("CottonTreeSmall")) { s.A0 = 0.045f * H; s.A1 = 0.075f * H; s.P0 = 3f; s.P1 = 4.5f; return true; }
            if (type.Contains("LollipopStar")) { s.Deg = true; s.A0 = 2f; s.A1 = 4f; s.P0 = 3f; s.P1 = 4.5f; s.Pivot = 0.3f; s.Gust = 0.7f; return true; } // the stick stays, the head swings
            if (type.Contains("Lollipop")) { s.Deg = true; s.A0 = 1.5f; s.A1 = 3f; s.P0 = 3f; s.P1 = 5f; s.Pivot = 0.3f; s.Gust = 0.7f; return true; }
            if (type.Contains("CandyCane")) { s.Deg = true; s.A0 = 0.5f; s.A1 = 1.5f; s.P0 = 4f; s.P1 = 6f; s.Pivot = 0.1f; s.Gust = 0.5f; return true; }
            if (type.Contains("FlowerBush") || type.Contains("FlowerSmall") || type.Contains("FlowerPatch") || (type.Contains("Clump") && !type.Contains("ClumpCrumb")))
            { s.A0 = 0.025f * H; s.A1 = 0.045f * H; s.P0 = 2f; s.P1 = 3.5f; s.Pivot = 0f; s.Gust = 0.6f; return true; }                     // flowers move more than leaves
            if (type.Contains("Bush") || type.Contains("Gumdrop") || type.Contains("CreamBulb"))
            { s.A0 = 0.015f * H; s.A1 = 0.035f * H; s.P0 = 2.5f; s.P1 = 4f; s.Pivot = 0f; s.Gust = 0.6f; return true; }
            return false;
        }

        public static void Build(Transform owner, Transform mapRoot, SweetCitadelPropData data, List<Renderer> all)
        {
            var decor = new GameObject("SC_Decor").transform;
            decor.SetParent(owner, false);
            bool castle = PlaceCastle(decor, data);
            foreach (SweetDecor d in data.Decor) if (!(castle && d.Group == "castle")) Place(decor, d);
            BuildSway(owner, mapRoot);
        }

        static void Place(Transform parent, SweetDecor d)
        {
            Sprite s = MapScenery.PropSprite(d.Type);
            if (s == null) return;
            SpriteRenderer sr = ProceduralSprites.Child(parent, d.Type, s);
            Vector2 p = SweetCitadelAmbience.World(d.X, d.Y);
            sr.transform.position = new Vector3(p.x, p.y, 0f);
            float k = d.Scale > 0f ? d.Scale : 1f;
            sr.transform.localScale = new Vector3(d.Flip ? -k : k, k, 1f);
            if (d.Tint > 0f && d.Tint < 1f) sr.color = new Color(d.Tint, d.Tint, d.Tint, 1f);   // blocking hedge rows (map 2 V5.2)
            sr.sortingOrder = d.SortY > 0f ? GameConfig.OrderBase(GameConfig.MapH - d.SortY * GameConfig.TileUnits) + d.Layer : GameConfig.GroundOrder + 4;
        }

        /// <summary>Sweet Citadel 2 castle hook: the castle-v4 base (flat, under every unit) and top (y-sorted at SortY) when their sprites exist in
        /// Resources; then the fallback castle pieces (decor group "castle") are not drawn. False (fallback stays) while the art is missing.</summary>
        static bool PlaceCastle(Transform parent, SweetCitadelPropData data)
        {
            bool any = false;
            foreach (SweetCastleHook c in data.Castle)
            {
                Sprite b = HookSprite(c.Base), t = HookSprite(c.Top);
                if (b == null && t == null) continue;
                Vector2 p = SweetCitadelAmbience.World(c.X, c.Y);
                float k = c.Scale > 0f ? c.Scale : 1f;
                if (b != null) Put(parent, c.Base, b, p, k, GameConfig.GroundOrder + 3);
                if (t != null) Put(parent, c.Top, t, p, k, GameConfig.OrderBase(GameConfig.MapH - (c.SortY > 0f ? c.SortY : c.Y) * GameConfig.TileUnits));
                any = true;
            }
            return any;
        }

        /// <summary>The hook art, or null without the "missing prop art" warning while the castle-v4 sprite is not delivered yet.</summary>
        static Sprite HookSprite(string name)
        {
            if (string.IsNullOrEmpty(name) || Resources.Load<Texture2D>("Sprites/village/props/" + name) == null) return null;
            return MapScenery.PropSprite(name);
        }

        static void Put(Transform parent, string name, Sprite s, Vector2 p, float k, int order)
        {
            SpriteRenderer sr = ProceduralSprites.Child(parent, name, s);
            sr.transform.position = new Vector3(p.x, p.y, 0f);
            sr.transform.localScale = new Vector3(k, k, 1f);
            sr.sortingOrder = order;
        }

        /// <summary>Shadow casters of the standing decor (bushes, flower bushes, jars...: the ones with a SunshoreShadowProfile row), for StaticPropShadows.
        /// Pieces on the tea table (SortY) and flat ones (rug, crumbs, small flowers: no row) throw none.</summary>
        public static void AddCasters(IGameMap map, List<StaticPropShadows.Caster> list)
        {
            var sc = map as ISweetCitadelMap;
            if (sc == null) return;
            foreach (SweetDecor d in sc.Data.Decor)
            {
                SunshoreShadowProfile.Spec spec;
                PropDef def;
                // 16/12/2026: standing decor (SortY: hedge bushes, fences, candy towers, the gate) now grounds too; only the pieces ON the tea table stay without
                if (d.Flat || (d.SortY > 0f && OnTable(d.Type)) || !SunshoreShadowProfile.TryGet(d.Type, out spec) || !VillagePropDefs.TryGet(d.Type, out def)) continue;
                list.Add(new StaticPropShadows.Caster
                {
                    Shape = StaticPropShadows.Shape.Decor, Base = SweetCitadelAmbience.World(d.X, d.Y),
                    W = def.W * GameConfig.TileUnits * d.Scale, H = def.H * GameConfig.TileUnits * d.Scale, Scale = d.Scale,
                    Sprite = "Sprites/village/props/" + d.Type, Flip = d.Flip, Sun = spec, HasSun = FakeSun.Sunshore,
                    Hash = StaticPropShadows.Hash(Mathf.RoundToInt(d.X * 8f), Mathf.RoundToInt(d.Y * 8f)),
                });
            }
            if (SweetCitadel2Map.Is(map)) { AddCastleContacts(sc.Data, list); AddPropPads(map, list); }
        }

        static bool OnTable(string t) { return t.IndexOf("Teacup", System.StringComparison.Ordinal) >= 0 || t.IndexOf("Teapot", System.StringComparison.Ordinal) >= 0 || t.IndexOf("TeaVase", System.StringComparison.Ordinal) >= 0; }

        /// <summary>Castle foot (16/12/2026): a row of soft contact ellipses along the castle base baseline (no cast: the facade is huge and the painted
        /// plaza has no shadow there), skipping the open stairs. Contact alpha 0.25 (user 16/12), tucked half a tile up under the wall foot.</summary>
        static void AddCastleContacts(SweetCitadelPropData data, List<StaticPropShadows.Caster> list)
        {
            foreach (SweetCastleHook c in data.Castle)
            {
                if (string.IsNullOrEmpty(c.Base)) continue;
                var spec = new SunshoreShadowProfile.Spec(0.25f, 0f, 0f);
                for (float x = CastleX0; x <= CastleX1; x += 1.2f)   // overlapping ellipses = one continuous soft band (2.5 read as separate blobs, A/B 16/12)
                {
                    if (x > StairsX0 && x < StairsX1) continue;
                    list.Add(new StaticPropShadows.Caster
                    {
                        Shape = StaticPropShadows.Shape.Decor, Base = SweetCitadelAmbience.World(x, c.Y - 0.55f), W = 3.2f * GameConfig.TileUnits, H = 3f * GameConfig.TileUnits,
                        Scale = 1f, Sprite = "Sprites/village/props/" + c.Base, Sun = spec, HasSun = FakeSun.Sunshore, Hash = StaticPropShadows.Hash(Mathf.RoundToInt(x * 8f), 0),
                    });
                }
            }
        }
        /// <summary>V6.4 (ChatGPT review 16/12: props feel flat on the floor): an extra wide soft contact pad (alpha 0.18, 1.3 x the sprite width) under every
        /// blocking prop of map 2 (trees, lamps, lollipops, candy canes, cookie rocks), on top of their own contact + cast (max-blended, never stacked).</summary>
        static void AddPropPads(IGameMap map, List<StaticPropShadows.Caster> list)
        {
            var spec = new SunshoreShadowProfile.Spec(0.18f, 0f, 0f);
            foreach (MapProp p in map.Props)
            {
                PropDef d;
                if (!VillagePropDefs.TryGet(p.Type, out d) || !p.Type.StartsWith("scp", System.StringComparison.Ordinal)) continue;
                list.Add(new StaticPropShadows.Caster
                {
                    Shape = StaticPropShadows.Shape.Decor, Base = new Vector2((p.Tx + d.FootW * 0.5f) * GameConfig.TileUnits, GameConfig.MapH - (p.Ty + 1) * GameConfig.TileUnits),
                    W = Mathf.Min(d.W, 4f) * 1.3f * GameConfig.TileUnits, H = d.H * GameConfig.TileUnits, Scale = 1f, Sprite = "Sprites/village/props/" + p.Type,
                    Sun = spec, HasSun = FakeSun.Sunshore, Hash = StaticPropShadows.Hash(p.Tx * 3 + 1, p.Ty * 3 + 1),
                });
            }
        }

        const float CastleX0 = 25.5f, CastleX1 = 70.5f, StairsX0 = 43.5f, StairsX1 = 52.5f;   // castle-v4 base span / open stairs on map 2 (build log: x 24.11-72.11)

        /// <summary>Each swaying scp* sprite becomes a strip mesh with the same art, order and mirror, bent by SunshoreSway; the sprite is hidden.</summary>
        static void BuildSway(Transform owner, Transform mapRoot)
        {
            Shader sh = Resources.Load<Shader>("Shaders/SunshoreSway");
            if (sh == null || !sh.isSupported) return;
            var mats = new Dictionary<Texture, Material>();
            var meshes = new Dictionary<Vector2, Mesh>();
            foreach (SpriteRenderer sr in mapRoot.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Sway w;
                if (sr.sprite == null || !sr.enabled || !sr.name.StartsWith("scp", System.StringComparison.Ordinal) || !SwayOf(sr.name, out w)) continue;
                Texture tex = sr.sprite.texture;
                Material m;
                if (!mats.TryGetValue(tex, out m)) { m = new Material(sh) { name = "SC_Sway_" + sr.name, hideFlags = HideFlags.DontSave, mainTexture = tex }; mats[tex] = m; }
                Vector2 size = sr.sprite.bounds.size;
                Mesh mesh;
                if (!meshes.TryGetValue(size, out mesh)) { mesh = SunshoreAmbience.StripMesh(size.x, size.y); meshes[size] = mesh; }
                var go = new GameObject("SC_Sway_" + sr.name);
                go.transform.SetParent(owner, false);
                Vector3 pos = sr.transform.position;
                go.transform.position = new Vector3(pos.x, pos.y, pos.y * SunshoreGroundCover.DepthPerUnit); // equal orders: the lower plant draws in front
                Vector3 sc = sr.transform.lossyScale;
                go.transform.localScale = new Vector3(sc.x, sc.y, 1f);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = m;
                mr.sortingOrder = sr.sortingOrder;
                float amp = Random.Range(w.A0, w.A1);
                if (w.Deg) amp = size.y * Mathf.Tan(amp * Mathf.Deg2Rad);
                amp = Mathf.Min(amp, size.y * 0.25f);                                          // tiny flower patches never fold over
                var mpb = new MaterialPropertyBlock();
                mpb.SetFloat("_Amp", amp / Mathf.Max(0.001f, Mathf.Abs(sc.x)) / Mathf.Sign(sc.x)); // object space; a mirrored plant still leans east in a gust
                mpb.SetFloat("_Period", Random.Range(w.P0, w.P1));
                mpb.SetFloat("_Phase", Random.value);
                mpb.SetFloat("_Pivot", w.Pivot);
                mpb.SetFloat("_Gust", w.Gust);
                mpb.SetColor("_Tint", sr.color);
                mr.SetPropertyBlock(mpb);
                sr.enabled = false;
            }
        }
    }
}
