using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// One strip following the ground spline. The downstream UV uses accumulated
    /// arc length, continuous even under a bridge. Tile rows define the deck gaps.
    /// Textures (art agent): Sprites/fx/sweet-citadel/river-flow, river-highlight, river-noise (tileable, wrap Repeat). Collision is the rows' business.
    /// </summary>
    public static class SweetChocolateRiver
    {
        public sealed class Lanes
        {
            public Vector2[] Sections;
            public int FirstRow, LastRow;
            public readonly List<Vector2Int> Bridges = new List<Vector2Int>();

            public Vector2 At(float row)
            {
                float sample = Mathf.Clamp(row * 4, 0, Sections.Length - 1);
                int i = Mathf.Min((int)sample, Sections.Length - 2);
                return Vector2.Lerp(Sections[i], Sections[i + 1], sample - i);
            }
        }

        public static Lanes Build(Transform owner, TileMapBase tiles, List<Renderer> all)
        {
            var map = tiles as SweetCitadel1Map;
            if (map == null || map.Data.River.Length != tiles.Height * 4 + 1) return null;
            var lanes = new Lanes { Sections = map.Data.River, FirstRow = 0, LastRow = tiles.Height - 1 };
            var verts = new List<Vector3>();
            var flow = new List<Vector2>();
            var bank = new List<Vector2>();
            var tris = new List<int>();
            float distance = 0;
            for (int y = 2; y < tiles.Height - 4; y++)
            {
                if (tiles.CharAt((int)lanes.At(y + .5f).x, y) != 'g') continue;
                int start = y;
                while (y + 1 < tiles.Height && tiles.CharAt((int)lanes.At(y + 1.5f).x, y + 1) == 'g') y++;
                lanes.Bridges.Add(new Vector2Int(start, y));
            }
            const int spans = 8;
            for (int i = 0; i < lanes.Sections.Length; i++)
            {
                Vector2 section = lanes.Sections[i];
                float row = i * .25f;
                if (i > 0)
                    distance += new Vector2(section.x - lanes.Sections[i - 1].x, .25f).magnitude;
                bool onDeck = false;
                foreach (var bridge in lanes.Bridges)
                    if (row >= bridge.x && row < bridge.y + 1) onDeck = true;
                for (int j = 0; j <= spans; j++)
                {
                    float u = j * (2f / spans) - 1;
                    int v = verts.Count;
                    verts.Add(new Vector3((section.x + u * section.y) * SweetCitadelAmbience.T,
                                          GameConfig.MapH - row * SweetCitadelAmbience.T, 0));
                    flow.Add(new Vector2(u * 4, -distance));
                    bank.Add(new Vector2((1 - Mathf.Abs(u)) * section.y, 0));
                    if (onDeck || j == spans || i == lanes.Sections.Length - 1) continue;
                    int next = v + spans + 1;
                    tris.Add(v); tris.Add(v + 1); tris.Add(next);
                    tris.Add(v + 1); tris.Add(next + 1); tris.Add(next);
                }
            }
            Shader sh = Resources.Load<Shader>("Shaders/ChocolateRiver");
            if (sh == null || !sh.isSupported || verts.Count == 0) return lanes;
            var mesh = new Mesh { name = "SC_River", hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.SetUVs(1, flow); mesh.SetUVs(2, bank); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var mat = new Material(sh) { name = "SC_River", hideFlags = HideFlags.DontSave };
            if (!Repeat(mat, "_FlowTex", "river-flow")) mat.SetColor("_Tint", new Color(0x89 / 255f, 0x51 / 255f, 0x3B / 255f, 1f)); // no art: plain chocolate body
            Repeat(mat, "_HighTex", "river-highlight");
            Repeat(mat, "_NoiseTex", "river-noise");
            var go = new GameObject("SC_River");
            go.transform.SetParent(owner, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = GameConfig.GroundOrder + 2;   // over the painted bed, under the candies (+3), decor (+4) and every unit
            all.Add(mr);
            return lanes;
        }

        static bool Repeat(Material m, string prop, string name)
        {
            Texture2D t = Resources.Load<Texture2D>(SweetCitadelAmbience.Art + name);
            if (t == null) return false;
            t.wrapMode = TextureWrapMode.Repeat;
            m.SetTexture(prop, t);
            return true;
        }
    }
}
