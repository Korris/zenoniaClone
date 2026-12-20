using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The leap's flame trail of Inferno Crash V2: a mesh ribbon (spec: Mesh Trail) laid along the hero's arc over the last ~150 ms, drawn by the
    /// shader's trail kind (InfernoCrash.shader kind 13: flame noise scrolls along it, hot core, red rim, tapering to nothing). Width 0.55-0.75 tiles at
    /// the head. Replaces the straight ArcRibbonFx streak (it read as a red bar) and the fan of painted feathers.
    /// </summary>
    internal sealed class InfernoCrashTrail
    {
        const int N = 22;
        const float Seconds = 120f, HeadWidth = 12f;
        readonly Mesh mesh;
        readonly Vector3[] points = new Vector3[N * 2];
        readonly Color32[] colors = new Color32[N * 2];

        public InfernoCrashTrail(Transform parent, Material mat, int order)
        {
            var go = new GameObject("Inferno trail", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.sortingOrder = order;
            mesh = new Mesh { name = "Inferno trail" };
            mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var uv0 = new Vector3[N * 2];
            var uv1 = new Vector2[N * 2];
            var tris = new int[(N - 1) * 6];
            for (int i = 0; i < N; i++)
            {
                float along = i / (float)(N - 1);
                uv0[i * 2] = uv0[i * 2 + 1] = new Vector3(0f, 0f, InfernoCrashArt.Trail);
                uv1[i * 2] = new Vector2(along, 0f); uv1[i * 2 + 1] = new Vector2(along, 1f);
                if (i == N - 1) continue;
                int v = i * 2, n = i * 6;
                tris[n] = v; tris[n + 1] = v + 1; tris[n + 2] = v + 2; tris[n + 3] = v + 1; tris[n + 4] = v + 3; tris[n + 5] = v + 2;
            }
            mesh.vertices = points;
            mesh.SetUVs(0, uv0); mesh.SetUVs(1, uv1);
            mesh.triangles = tris;
        }

        /// <summary>Lays the ribbon at host time t (ms): sample i is where the hero was i / (N - 1) * 150 ms ago; visible from 100 ms to just after the landing.</summary>
        public void Draw(float t, float landMs, Func<float, Vector2> bodyAt, float strength)
        {
            float alpha = strength * .95f * Mathf.SmoothStep(0f, 1f, (t - 90f) / 60f) * (1f - Mathf.SmoothStep(0f, 1f, (t - landMs) / 90f));
            for (int i = 0; i < N; i++)
            {
                float along = i / (float)(N - 1);
                Vector2 bend = new Vector2(Mathf.Sin(along * Mathf.PI) * 7f, 0f); // the slash bows out to the sword side: a curve, not a straight bar
                Vector2 p = bodyAt(t - along * Seconds) + new Vector2(0f, 4f) + bend;
                Vector2 q = bodyAt(t - along * Seconds - 12f) + new Vector2(0f, 4f) + new Vector2(Mathf.Sin(Mathf.Max(0f, along - .02f) * Mathf.PI) * 7f, 0f);
                Vector2 dir = p - q;
                dir = dir.sqrMagnitude < .0001f ? Vector2.right : dir.normalized;
                Vector2 side = new Vector2(-dir.y, dir.x) * (HeadWidth * .5f * (1f - along * .9f));
                points[i * 2] = p - side; points[i * 2 + 1] = p + side;
                byte a = (byte)(255f * Mathf.Clamp01(alpha * (1f - along * .35f)));
                colors[i * 2] = colors[i * 2 + 1] = new Color32(0, 0, 80, a);
            }
            mesh.vertices = points;
            mesh.colors32 = colors;
            mesh.RecalculateBounds();
        }

        public void Release() { if (mesh != null) UnityEngine.Object.Destroy(mesh); }
    }
}
