using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sunshore Beach static shadows drawn every frame into the screen-resolution shadow mask instead of a baked map texture (ChatGPT in-game review
    /// round 2, 13/12/2026 "Shadow &amp; Grounding V2.1": the runtime shadows were soft ovals with no readable outline; the dump showed palm crowns
    /// collapsed into a thin line). Why: the baked cache is capped at 2048 texels for a 2304-unit map (~0.9 texel per unit, ~6 screen px per texel at
    /// 1080p, so every contact / cast edge was a blur and a shell contact was ~1 texel), and the shear projection with a near-horizontal sun squeezed
    /// a whole crown into a sliver.
    /// Now, built once per map from StaticPropShadows.Casters (props + ground cover + sand scatter, V2.1 rows of SunshoreShadowProfile):
    ///  - Contacts: one mesh of feathered ellipses (GroundShadowMask pass 0 format: uv -1..1, colour r = feather, a = alpha) incl. the cluster patches;
    ///  - Casts: one mesh per sprite texture, each sprite projected as a lying silhouette: its height runs along FakeSun.Direction for L x H, its width
    ///    across it (perpendicular, x CastWidth x CastDepth), so a palm reads as trunk line + lobed crown patch and a chair as its own outline; flat sand
    ///    decals are their own rotated footprint slid a little down-sun. PropShadowBake pass 3 (vertex alpha, atlas uv), BlendOp Max.
    /// Cost per frame: 1 contact draw + one draw per texture (~30), a few thousand quads, into the mask GroundShadowRenderer already renders.
    /// </summary>
    public static class SunshoreShadowMeshes
    {
        public sealed class Group { public Texture Tex; public Mesh Mesh; }

        /// <summary>Crown / outline width of a cast relative to the sprite width (ChatGPT: 0.65-0.80) and its depth on the ground (3/4 view squash).</summary>
        const float CastWidth = 0.72f, CastDepth = 0.45f;

        public static Mesh Contacts;
        public static readonly List<Group> Casts = new List<Group>();

        static readonly List<Vector3> cv = new List<Vector3>(); static readonly List<Vector2> cuv = new List<Vector2>();
        static readonly List<Color> ccol = new List<Color>(); static readonly List<int> ctri = new List<int>();

        sealed class Buf { public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Vector2> Uv = new List<Vector2>(); public readonly List<Color> C = new List<Color>(); public readonly List<int> T = new List<int>(); }

        public static void Release()
        {
            if (Contacts != null) Object.Destroy(Contacts);
            Contacts = null;
            foreach (Group g in Casts) if (g.Mesh != null) Object.Destroy(g.Mesh);
            Casts.Clear();
        }

        /// <summary>Builds the contact mesh and the per-texture cast meshes of `map` (Sunshore only).</summary>
        public static void Build(IGameMap map)
        {
            Release();
            cv.Clear(); cuv.Clear(); ccol.Clear(); ctri.Clear();
            var bufs = new Dictionary<string, Buf>();
            Vector2 d = FakeSun.Direction, p = new Vector2(-d.y, d.x);
            foreach (StaticPropShadows.Caster c in StaticPropShadows.Casters(map))
            {
                if (!c.HasSun) continue;
                AddContact(c);
                if (c.Sun.Cast <= 0f) continue;
                Texture2D tex = SpriteSheet.TryLoad(c.Sprite);
                if (tex == null) continue;
                Buf b;
                if (!bufs.TryGetValue(c.Sprite, out b)) { b = new Buf(); bufs[c.Sprite] = b; }
                AddCast(b, c, tex, d, p);
            }
            SunshoreGroundCover.StampPatches((ctr, rx, ry, a, f) => Ellipse(ctr, new Vector2(rx, 0f), new Vector2(0f, ry), a, f));
            Contacts = Make("SunshoreContacts", cv, cuv, ccol, ctri);
            foreach (KeyValuePair<string, Buf> kv in bufs)
                Casts.Add(new Group { Tex = SpriteSheet.TryLoad(kv.Key), Mesh = Make("SunshoreCast", kv.Value.V, kv.Value.Uv, kv.Value.C, kv.Value.T) });
        }

        static Mesh Make(string name, List<Vector3> v, List<Vector2> uv, List<Color> c, List<int> t)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Same contact shapes as StaticPropShadows.StampSunshore (palm: firm 1.2 x trunk + faint crown patch; pole; decor; flat decal oval).</summary>
        static void AddContact(StaticPropShadows.Caster c)
        {
            float a = c.Sun.Contact, w = c.W, h = c.H, f = 0.14f;
            Vector2 b = c.Base;
            if (c.Sun.Flat)
            {
                float r = c.Rot * Mathf.Deg2Rad;
                Vector2 ax = new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * (w * 0.42f), ay = new Vector2(-Mathf.Sin(r), Mathf.Cos(r)) * Mathf.Max(0.8f, h * 0.09f);
                Ellipse(b + new Vector2(0f, h * 0.10f), ax, ay, a, 0.10f);   // overlaps the sprite bottom: no gap (V2.1: 1 px over the object)
                return;
            }
            if (c.Shape == StaticPropShadows.Shape.Tree)
            {
                float crown = w * 0.9f, trunk = w * 0.18f;
                Ellipse(b + FakeSun.Along(0.4f), new Vector2(trunk * 0.6f, 0f), new Vector2(0f, Mathf.Max(1.4f, trunk * 0.14f)), a, f);
                Ellipse(b + FakeSun.Along(crown * 0.08f), new Vector2(crown * 0.39f, 0f), new Vector2(0f, crown * 0.13f), 0.10f, 0.45f);
                return;
            }
            bool pole = c.Sprite.IndexOf("Umbrella", System.StringComparison.Ordinal) >= 0;
            float rx = w * (pole ? 0.12f : c.Shape == StaticPropShadows.Shape.Decor ? 0.36f : 0.42f);
            Ellipse(b + new Vector2(0f, Mathf.Min(1f, h * 0.03f)), new Vector2(rx, 0f), new Vector2(0f, Mathf.Max(1.4f, rx * 0.32f)), a, f);
        }

        static void Ellipse(Vector2 ctr, Vector2 ax, Vector2 ay, float alpha, float feather)
        {
            int i = cv.Count;
            Vector2 p0 = ctr - ax - ay, p1 = ctr - ax + ay, p2 = ctr + ax + ay, p3 = ctr + ax - ay;
            cv.Add(p0); cv.Add(p1); cv.Add(p2); cv.Add(p3);
            cuv.Add(new Vector2(-1f, -1f)); cuv.Add(new Vector2(-1f, 1f)); cuv.Add(new Vector2(1f, 1f)); cuv.Add(new Vector2(1f, -1f));
            var col = new Color(feather, 0f, 0f, alpha);
            ccol.Add(col); ccol.Add(col); ccol.Add(col); ccol.Add(col);
            ctri.Add(i); ctri.Add(i + 1); ctri.Add(i + 2); ctri.Add(i); ctri.Add(i + 2); ctri.Add(i + 3);
        }

        /// <summary>One lying silhouette: corner (u, v) -> base + d (L sh v) + p (fx CastWidth CastDepth (u - 0.5)); flat decal: rotated footprint + d Length.</summary>
        static void AddCast(Buf b, StaticPropShadows.Caster c, Texture2D tex, Vector2 d, Vector2 p)
        {
            bool sub = c.Uv.z > 0f;
            float sw = sub ? c.W : tex.width / 4f * c.Scale, sh = sub ? c.H : tex.height / 4f * c.Scale;
            Vector4 uvr = sub ? c.Uv : new Vector4(0f, 0f, 1f, 1f);
            float fx = c.Flip ? -sw : sw;
            Vector2 o, ax, ay;   // corner(u, v) = o + ax u + ay v
            if (c.Sun.Flat)
            {
                float r = c.Rot * Mathf.Deg2Rad, cs = Mathf.Cos(r), sn = Mathf.Sin(r);
                ax = new Vector2(cs, sn) * fx; ay = new Vector2(-sn, cs) * sh;
                Vector2 centre = c.Base + new Vector2(0f, sh * 0.5f) + d * c.Sun.Length;
                o = centre - 0.5f * ax - 0.5f * ay;
            }
            else
            {
                ax = p * (fx * CastWidth * CastDepth); ay = d * (c.Sun.Length * sh);
                o = c.Base - 0.5f * ax;
            }
            int i = b.V.Count;
            b.V.Add(o); b.V.Add(o + ay); b.V.Add(o + ax + ay); b.V.Add(o + ax);
            b.Uv.Add(new Vector2(uvr.x, uvr.y)); b.Uv.Add(new Vector2(uvr.x, uvr.y + uvr.w)); b.Uv.Add(new Vector2(uvr.x + uvr.z, uvr.y + uvr.w)); b.Uv.Add(new Vector2(uvr.x + uvr.z, uvr.y));
            var col = new Color(1f, 1f, 1f, c.Sun.Cast);
            b.C.Add(col); b.C.Add(col); b.C.Add(col); b.C.Add(col);
            b.T.Add(i); b.T.Add(i + 1); b.T.Add(i + 2); b.T.Add(i); b.T.Add(i + 2); b.T.Add(i + 3);
        }
    }
}
