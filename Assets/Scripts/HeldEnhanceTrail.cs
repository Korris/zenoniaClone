using UnityEngine;
using L = ZenoniaProto.EnhanceSparkLooks;

namespace ZenoniaProto
{
    /// <summary>
    /// Swing trail of an enhanced item (Mesh Trail, sprite-rules RO3 rule): the tip's recent path, recorded only while the hero swings / casts,
    /// rebuilt each frame as up to three ribbons whose shape is the band's signature (EnhanceSparkLooks.TrailKind):
    ///   Solid one ribbon (+7, +15) · Dashed two pieces with a 20 % gap (+9) · Parallel two ribbons 2.8 u apart (+11) ·
    ///   Split a centre ribbon plus two pointed branches opening over the last 45 % of the tail (+13).
    /// LightTrail shader: alpha-blended body in the item colour (reads on snow) + a thin additive core. Tip positions are given in the holder's
    /// space (the hero's picture plane, tilted on 2.5D maps), so a hero walking mid-swing keeps its trail attached and the ribbon lies in that plane. Fixed arrays, Mesh.Set* with counts: no per-frame allocation.
    /// </summary>
    public sealed class HeldEnhanceTrail
    {
        const int Hist = 32, Pts = 10, MaxStrands = 3, MaxV = MaxStrands * Pts * 2, MaxI = MaxStrands * (Pts - 1) * 6;
        const float Jump = 12f; // u in one frame: a teleport / respawn, not a swing

        readonly Vector3[] hist = new Vector3[Hist];
        readonly float[] histT = new float[Hist];
        int head = -1, count;
        readonly Vector3[] verts = new Vector3[MaxV];
        readonly Color[] cols = new Color[MaxV];
        readonly Vector2[] uvs = new Vector2[MaxV];
        readonly int[] tris = new int[MaxI];
        readonly Mesh mesh;
        readonly MeshRenderer mr;
        readonly Transform tr;
        MaterialPropertyBlock block;
        Color lastBody = Color.clear;

        public HeldEnhanceTrail(Transform holder)
        {
            var go = new GameObject("EnhTrail");
            tr = go.transform;
            tr.SetParent(holder, false);
            mesh = new Mesh { name = "EnhTrail" };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = EnhanceSparkAssets.Trail;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.enabled = false;
        }

        /// <summary>One frame. record: the hand is swinging (tip samples are added). reset: the facing flipped or the hero jumped (history dropped).</summary>
        public void Tick(int band, Vector3 tip, bool record, bool reset, float reach, Color body, int order, float now)
        {
            L.Look look = L.For(band);
            if (look.Trail == L.TrailKind.None || mr.sharedMaterial == null) { Hide(); return; }
            if (reset || (count > 0 && (tip - hist[head]).sqrMagnitude > Jump * Jump)) count = 0;
            if (record) { head = (head + 1) % Hist; hist[head] = tip; histT[head] = now; if (count < Hist) count++; }
            float span = count > 1 ? Mathf.Min(look.TrailSec, now - histT[(head - count + 1 + Hist) % Hist]) : 0f;
            if (span <= 0.005f || now - histT[head] > look.TrailSec) { mr.enabled = false; return; }

            if (body != lastBody)
            {
                lastBody = body;
                if (block == null) block = new MaterialPropertyBlock();
                block.SetColor("_BodyColor", new Color(body.r, body.g, body.b, L.TrailBodyAlpha));
                mr.SetPropertyBlock(block);
            }
            Color core = Color.Lerp(body, Color.white, 0.75f);
            int nv = 0, ni = 0;
            float T = look.TrailSec, end = span; // age of the oldest sample still inside the trail time
            switch (look.Trail)
            {
                case L.TrailKind.Solid: Strand(look, now, 0f, end, 0f, 0f, 1f, core, ref nv, ref ni); break;
                case L.TrailKind.Dashed:
                    Strand(look, now, 0f, Mathf.Min(end, T * (0.5f - L.DashGap * 0.5f)), 0f, 0f, 1f, core, ref nv, ref ni);
                    Strand(look, now, T * (0.5f + L.DashGap * 0.5f), end, 0f, 0f, 1f, core, ref nv, ref ni);
                    break;
                case L.TrailKind.Parallel:
                    Strand(look, now, 0f, end, L.ParallelGap * 0.5f * reach, L.ParallelGap * 0.5f * reach, 1f, core, ref nv, ref ni);
                    Strand(look, now, 0f, end, -L.ParallelGap * 0.5f * reach, -L.ParallelGap * 0.5f * reach, 1f, core, ref nv, ref ni);
                    break;
                case L.TrailKind.Split: // centre spine 2.4 -> 1 u, two branches open to the 5 u total width at the end
                    Strand(look, now, 0f, end, 0f, 0f, 0.42f, core, ref nv, ref ni);
                    Strand(look, now, T * L.SplitAt, end, 0f, 2f * reach, 0.2f, core, ref nv, ref ni);
                    Strand(look, now, T * L.SplitAt, end, 0f, -2f * reach, 0.2f, core, ref nv, ref ni);
                    break;
            }
            if (ni == 0) { mr.enabled = false; return; }
            mesh.Clear();
            mesh.SetVertices(verts, 0, nv);
            mesh.SetColors(cols, 0, nv);
            mesh.SetUVs(0, uvs, 0, nv);
            mesh.SetTriangles(tris, 0, ni, 0, false);
            mesh.RecalculateBounds();
            mr.sortingOrder = FeelConfig.FxOrder + 2; // over the combo slash flash at the tip (ChatGPT review: the ribbon drowned under it)
            mr.enabled = true;
        }

        /// <summary>One ribbon over ages a0..a1 (s): offset across the path from off0 to off1 (u), width from head..tail of the look times widthK
        /// (Split branches: widthK of the head width at their root, pointed at the end).</summary>
        void Strand(L.Look look, float now, float a0, float a1, float off0, float off1, float widthK, Color core, ref int nv, ref int ni)
        {
            a0 = Mathf.Max(a0, now - histT[head]); // swing over: the head ages too, so the ribbon shrinks into its tail instead of piling up at the last point
            if (a1 - a0 < 0.004f || nv + Pts * 2 > MaxV) return;
            float T = look.TrailSec;
            int v0 = nv;
            for (int i = 0; i < Pts; i++)
            {
                float u = i / (float)(Pts - 1), age = Mathf.Lerp(a0, a1, u), g = age / T; // g: share of the full trail age (width / alpha ramps)
                Vector3 p = At(now - age);
                Vector3 n = At(now - age + 0.008f) - At(now - age - 0.008f);
                Vector2 nn = new Vector2(-n.y, n.x);
                nn = nn.sqrMagnitude > 1e-6f ? nn.normalized : Vector2.up;
                float w = look.Trail == L.TrailKind.Split && widthK < 0.3f
                    ? Mathf.Lerp(look.TrailHeadW * widthK * 2f, 0.15f, u)           // branch: wide root, sharp point
                    : Mathf.Lerp(look.TrailHeadW, look.Trail == L.TrailKind.Split ? 1f : look.TrailTailW, g) * (look.Trail == L.TrailKind.Split ? 1f : widthK);
                w *= L.TrailWidthK;
                Vector2 c = (Vector2)p + nn * Mathf.Lerp(off0, off1, u);
                float a = look.TrailAlpha * (1f - g) * (look.Trail == L.TrailKind.Solid && look.Kind == L.Kind.Flash && i == 0 ? 1.15f : 1f);
                verts[nv] = new Vector3(c.x - nn.x * w * 0.5f, c.y - nn.y * w * 0.5f, p.z);       // the trail object sits at the holder's origin
                verts[nv + 1] = new Vector3(c.x + nn.x * w * 0.5f, c.y + nn.y * w * 0.5f, p.z);
                cols[nv] = cols[nv + 1] = new Color(core.r, core.g, core.b, Mathf.Clamp01(a * lastBody.a));
                uvs[nv] = new Vector2(g, 0f);
                uvs[nv + 1] = new Vector2(g, 1f);
                nv += 2;
            }
            for (int i = 0; i < Pts - 1; i++)
            {
                int b = v0 + i * 2;
                tris[ni++] = b; tris[ni++] = b + 2; tris[ni++] = b + 1;
                tris[ni++] = b + 1; tris[ni++] = b + 2; tris[ni++] = b + 3;
            }
        }

        /// <summary>Recorded tip position at time t (linear between samples, clamped to the oldest / newest).</summary>
        Vector3 At(float t)
        {
            if (t >= histT[head]) return hist[head];
            for (int k = 1; k < count; k++)
            {
                int i = (head - k + Hist) % Hist, j = (i + 1) % Hist;
                if (histT[i] <= t) return Vector3.Lerp(hist[i], hist[j], Mathf.InverseLerp(histT[i], histT[j], t));
            }
            return hist[(head - count + 1 + Hist) % Hist];
        }

        public void Hide() { mr.enabled = false; count = 0; }
    }
}
