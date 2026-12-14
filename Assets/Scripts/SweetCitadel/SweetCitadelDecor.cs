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
            foreach (SweetDecor d in data.Decor) Place(decor, d);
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
            sr.sortingOrder = d.SortY > 0f ? GameConfig.OrderBase(GameConfig.MapH - d.SortY * GameConfig.TileUnits) + d.Layer : GameConfig.GroundOrder + 4;
        }

        /// <summary>Shadow casters of the standing decor (bushes, flower bushes, jars...: the ones with a SunshoreShadowProfile row), for StaticPropShadows.
        /// Pieces on the tea table (SortY) and flat ones (rug, crumbs, small flowers: no row) throw none.</summary>
        public static void AddCasters(IGameMap map, List<StaticPropShadows.Caster> list)
        {
            var sc = map as SweetCitadel1Map;
            if (sc == null) return;
            foreach (SweetDecor d in sc.Data.Decor)
            {
                SunshoreShadowProfile.Spec spec;
                PropDef def;
                if (d.SortY > 0f || d.Flat || !SunshoreShadowProfile.TryGet(d.Type, out spec) || !VillagePropDefs.TryGet(d.Type, out def)) continue;
                list.Add(new StaticPropShadows.Caster
                {
                    Shape = StaticPropShadows.Shape.Decor, Base = SweetCitadelAmbience.World(d.X, d.Y),
                    W = def.W * GameConfig.TileUnits * d.Scale, H = def.H * GameConfig.TileUnits * d.Scale, Scale = d.Scale,
                    Sprite = "Sprites/village/props/" + d.Type, Flip = d.Flip, Sun = spec, HasSun = FakeSun.Sunshore,
                    Hash = StaticPropShadows.Hash(Mathf.RoundToInt(d.X * 8f), Mathf.RoundToInt(d.Y * 8f)),
                });
            }
        }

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
                mr.SetPropertyBlock(mpb);
                sr.enabled = false;
            }
        }
    }
}
