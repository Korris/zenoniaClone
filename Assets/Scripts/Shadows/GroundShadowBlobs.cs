using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZenoniaProto
{
    /// <summary>
    /// Dynamic ground blobs (hero, pet, monster, boss, loot, NPC, turret). Each entity keeps its old "Shadow" SpriteRenderer and keeps driving it
    /// (position, width, enabled, fade alpha), so nothing in the entity code changes; registered here with <see cref="Attach"/>, that sprite is
    /// hidden (forceRenderingOff) while FakeSun is on and becomes one quad of a shared mesh rebuilt every frame from FakeSun's rules.
    /// GroundShadowRenderer draws the mesh into the max-opacity mask (one draw call for all blobs, no per-blob material).
    /// </summary>
    public static class GroundShadowBlobs
    {
        sealed class Entry
        {
            public SpriteRenderer Sr;
            public ShadowKind Kind;
            public Transform Lifted;   // part raised off the ground (hero lean, monster body); its local y = height
            public float BaseAlpha;    // the old sprite's full-strength alpha: its current alpha / this = fade
            public Renderer HeightFrom; // drawn body: its height sizes the profile shadow (null = 2.1 x the body width)
            public float Height;        // fixed drawn height in world units (> 0 wins over HeightFrom)
            public SpriteRenderer[] Layers;
        }

        static readonly List<Entry> Entries = new List<Entry>();
        static readonly List<Vector3> Verts = new List<Vector3>();
        static readonly List<Vector2> Uvs = new List<Vector2>();
        static readonly List<Color> Cols = new List<Color>();
        static readonly List<int> Tris = new List<int>();
        static Mesh mesh;

        /// <summary>Registers an entity's old shadow sprite. `lifted`: the transform raised when the unit leaves the ground (null = never).</summary>
        /// `heightFrom`: the drawn body, whose height sizes the shadow on maps with a MapEnvironmentProfile.
        /// `height` > 0: the drawn character height in world units (fixed-size figures such as the Astral Kin hero).
        public static void Attach(SpriteRenderer shadowSr, ShadowKind kind, Transform lifted = null, float baseAlpha = 0.3f, Renderer heightFrom = null, float height = 0f, SpriteRenderer[] layers = null)
        {
            if (shadowSr == null) return;
            if (layers == null && heightFrom is SpriteRenderer body) layers = new[] { body };
            Entries.Add(new Entry { Sr = shadowSr, Kind = kind, Lifted = lifted, BaseAlpha = Mathf.Max(0.01f, baseAlpha), HeightFrom = heightFrom, Height = height, Layers = layers });
        }

        /// <summary>Body width per unit of the old shadow sprite width (hero 12 = ~0.85 body, monster HitW + 2 = ~0.95, boss = foot core).</summary>
        static float BodyPerShadow(ShadowKind k)
        {
            switch (k) { case ShadowKind.Hero: return 1.18f; case ShadowKind.Boss: return 1.5f; case ShadowKind.Pet: return 1f; default: return 1.05f; }
        }

        /// <summary>The shared blob mesh (world space, z = 0), filled by <see cref="Rebuild"/>.</summary>
        public static Mesh Mesh
        {
            get
            {
                if (mesh == null) { mesh = new Mesh { name = "GroundShadowBlobs" }; mesh.MarkDynamic(); }
                return mesh;
            }
        }

        /// <summary>Rebuilds the mesh from every live entity inside `view` (world rect). Old sprites are hidden while `on`, shown again when off.</summary>
        public static int Rebuild(bool on, Rect view)
        {
            casts.Clear();
            beach = on && SunshoreHarmony.ActiveFor(MapRegistry.Current) && !PerfToggles.Off("shadowcasts");
            Verts.Clear(); Uvs.Clear(); Cols.Clear(); Tris.Clear();
            // Character-screen previews film a HeroRenderer far outside the map with their own camera: those keep their old sprite shadow.
            Rect world = on && MapRegistry.Current != null ? new Rect(-64f, -64f, GameConfig.MapW + 128f, GameConfig.MapH + 128f) : new Rect();
            for (int i = Entries.Count - 1; i >= 0; i--)
            {
                Entry e = Entries[i];
                if ((object)e.Sr == null || e.Sr == null) { Entries.RemoveAt(i); continue; } // entity destroyed
                Vector3 p = e.Sr.transform.position;
                bool hide = on && world.Contains(new Vector2(p.x, p.y));
                if (e.Sr.forceRenderingOff != hide) e.Sr.forceRenderingOff = hide;
                if (!hide || !e.Sr.enabled || !e.Sr.gameObject.activeInHierarchy) continue;
                AddEntry(e, view);
            }
            Mesh m = Mesh;
            m.Clear();
            m.SetVertices(Verts);
            m.SetUVs(0, Uvs);
            m.SetColors(Cols);
            m.SetTriangles(Tris, 0, false);
            m.bounds = new Bounds(new Vector3(view.center.x, view.center.y, 0f), new Vector3(view.width + 64f, view.height + 64f, 10f));
            return Verts.Count / 4;
        }

        static void AddEntry(Entry e, Rect view)
        {
            Transform t = e.Sr.transform;
            Vector3 p = t.position;
            float width = Mathf.Abs(t.lossyScale.x);
            if (!view.Overlaps(new Rect(p.x - width, p.y - width, width * 2f, width * 2f))) return; // off screen
            BlobRule rule = FakeSun.Blob(e.Kind);
            float fade = Mathf.Clamp01(e.Sr.color.a / e.BaseAlpha);
            if (fade <= 0.01f) return;
            float height = Mathf.Max(0f, (e.Lifted != null ? e.Lifted.localPosition.y : 0f) - t.localPosition.y); // pets hover by pushing their shadow down
            float k = Mathf.Clamp01(height / FakeSun.LiftFull);
            MapEnvironmentProfile prof = FakeSun.Profile;
            if (prof != null && e.Kind != ShadowKind.Loot) { AddProfiled(e, prof, new Vector2(p.x, p.y), width, k, fade); return; }
            width *= rule.WidthMul * (1f + FakeSun.LiftGrow * k);
            float alpha = rule.Alpha * fade * (1f - FakeSun.LiftFade * k);
            Vector2 c = new Vector2(p.x, p.y) + FakeSun.Along(width * rule.OffsetShare);
            AddQuad(c, width * 0.5f, width * 0.5f * FakeSun.UnitBlobDepth, alpha, FakeSun.UnitFeather);
            float cast = FakeSun.UnitCastAlpha; // Sunshore: directional sun shadow of a standing unit (heroes / monsters / NPCs; not loot)
            if (cast > 0f && e.Kind != ShadowKind.Loot)
            {
                float len = FakeSun.UnitCastLength * width * 2.4f * (1f - 0.5f * k); // body height ~2.4 x the shadow width; shorter while airborne
                Vector2 d = FakeSun.Direction;
                AddAxisQuad(new Vector2(p.x, p.y) + d * (len * 0.55f), d * (len * 0.55f + width * 0.1f), new Vector2(-d.y, d.x) * (width * 0.36f), cast * fade * (1f - FakeSun.LiftFade * k), 0.35f);
            }
            if (e.Kind == ShadowKind.Boss) // a small darker contact patch under the belly (spec 2.4)
            {
                float cw = width * FakeSun.BossContactShare;
                AddQuad(new Vector2(p.x, p.y) + FakeSun.Along(cw * 0.1f), cw * 0.5f, cw * 0.5f * FakeSun.BlobDepth, FakeSun.BossContactAlpha * fade * (1f - FakeSun.LiftFade * k));
            }
        }

        /// <summary>Map with a MapEnvironmentProfile (rules section 4): contact ellipse at the feet + soft cast along the map's sun, sized from the body.</summary>
        static void AddProfiled(Entry e, MapEnvironmentProfile prof, Vector2 feet, float shadowWidth, float lift, float fade)
        {
            float body = shadowWidth * BodyPerShadow(e.Kind);
            float h = body * 2.1f;
            if (e.Height > 0f)
            {
                Transform actor = e.Sr.transform.parent;
                h = e.Height * (e.Layers != null && actor != null ? Mathf.Abs(actor.lossyScale.y) : 1f);
            }
            else if (e.HeightFrom != null && e.HeightFrom.enabled) h = Mathf.Clamp(e.HeightFrom.bounds.size.y, body * 1.5f, body * 3.2f);
            UnitShadowShape s = UnitShadowShape.Compute(prof, body, h, lift, fade);
            bool anime = beach && VisualPresetManager.AnimeLight;
            float cast = anime ? Mathf.Min(prof.AlphaCap, s.CastAlpha * 1.48f) : s.CastAlpha;
            if (cast > 0f && !QueueSilhouette(e, feet, cast, anime ? h : 0f))
            {
                Vector2 d = FakeSun.Direction;
                // cast starts under the feet and fades out at its far end (feather 0.45 = soft 6-10 px edge at 720p)
                float length = s.CastLength * (anime ? 1.17f : 1f);
                AddAxisQuad(feet + d * (length * 0.5f), d * (length * 0.5f + s.ContactRx * 0.3f), new Vector2(-d.y, d.x) * s.CastHalfWidth, cast, 0.45f, true);
            }
            float contact = VisualPresetManager.SoftWorld ? Mathf.Min(prof.AlphaCap, s.ContactAlpha * (anime ? 1.36f : 1.22f)) : s.ContactAlpha;
            bool grounded = anime && (e.Kind == ShadowKind.Hero || e.Kind == ShadowKind.Monster);
            if (grounded)
            {
                // A tapered contact core under the soles, separate from the long cast.
                AddQuad(feet, s.ContactRx * 1.06f, s.ContactRy * 1.12f,
                    Mathf.Min(prof.AlphaCap, contact * 1.26f), .30f);
                AddQuad(feet, s.ContactRx * 1.31f, s.ContactRy * 1.6f, contact * .69f, .63f);
            }
            else AddQuad(feet, s.ContactRx, s.ContactRy, contact, .30f);
            if (e.Kind == ShadowKind.Boss)
            {
                float cw = s.ContactRx * FakeSun.BossContactShare;
                AddQuad(feet, cw, s.ContactRy * 0.6f, Mathf.Min(prof.AlphaCap, s.ContactAlpha + 0.08f), 0.30f);
            }
        }

        struct Cast { public SpriteRenderer Layer; public Vector4 Feet; }
        static readonly List<Cast> casts = new List<Cast>();
        static bool beach;
        static readonly int CastTex = Shader.PropertyToID("_UnitCastTex"), CastFeet = Shader.PropertyToID("_UnitCastFeet"),
            CastDir = Shader.PropertyToID("_UnitCastDirection");

        static bool QueueSilhouette(Entry e, Vector2 feet, float alpha, float fadeHeight)
        {
            if (!beach || e.Layers == null) return false;
            int start = casts.Count;
            foreach (var r in e.Layers)
            {
                if (!r || r == e.Sr || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy || !r.sprite) continue;
                casts.Add(new Cast { Layer = r, Feet = new Vector4(feet.x, feet.y, alpha * 1.24f, fadeHeight) });
            }
            return casts.Count > start;
        }

        public static void DrawSilhouettes(CommandBuffer cb, Material mask)
        {
            if (casts.Count == 0) return;
            Vector2 d = FakeSun.Direction;
            cb.SetGlobalVector(CastDir, new Vector4(d.x, d.y, 0f, 0f));
            foreach (var cast in casts)
            {
                cb.SetGlobalTexture(CastTex, cast.Layer.sprite.texture);
                cb.SetGlobalVector(CastFeet, cast.Feet);
                cb.DrawRenderer(cast.Layer, mask, 0, 2);
            }
        }

        /// <summary>One ellipse quad: uv -1..1 (the mask shader turns it into a feathered disc), colour a = alpha, r = feather.</summary>
        static void AddQuad(Vector2 c, float rx, float ry, float alpha) { AddQuad(c, rx, ry, alpha, FakeSun.Feather); }

        static void AddQuad(Vector2 c, float rx, float ry, float alpha, float feather)
        {
            AddAxisQuad(c, new Vector2(rx, 0f), new Vector2(0f, ry), alpha, feather);
        }

        /// <summary>Ellipse quad with arbitrary half axes `ax` (uv x) and `ay` (uv y): the sun-aligned cast of a unit.</summary>
        static void AddAxisQuad(Vector2 c, Vector2 ax, Vector2 ay, float alpha, float feather, bool cast = false)
        {
            int b = Verts.Count;
            Vector2 p0 = c - ax - ay, p1 = c - ax + ay, p2 = c + ax + ay, p3 = c + ax - ay;
            Verts.Add(new Vector3(p0.x, p0.y, 0f)); Verts.Add(new Vector3(p1.x, p1.y, 0f));
            Verts.Add(new Vector3(p2.x, p2.y, 0f)); Verts.Add(new Vector3(p3.x, p3.y, 0f));
            Uvs.Add(new Vector2(-1f, -1f)); Uvs.Add(new Vector2(-1f, 1f)); Uvs.Add(new Vector2(1f, 1f)); Uvs.Add(new Vector2(1f, -1f));
            var col = new Color(feather, cast ? 1f : 0f, 0f, alpha); // g = 1: cast, drawn into the mask's green channel (profile cast colour)
            Cols.Add(col); Cols.Add(col); Cols.Add(col); Cols.Add(col);
            Tris.Add(b); Tris.Add(b + 1); Tris.Add(b + 2); Tris.Add(b); Tris.Add(b + 2); Tris.Add(b + 3);
        }
    }
}
