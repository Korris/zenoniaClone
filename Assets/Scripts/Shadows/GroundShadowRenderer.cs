using UnityEngine;
using UnityEngine.Rendering;

namespace ZenoniaProto
{
    /// <summary>
    /// Draws every ground shadow of FakeSun in two steps, on the gameplay camera:
    /// 1. Before the camera culls (after every Update / LateUpdate moved units and the camera), a command buffer clears a low-res R8 mask over the
    ///    visible world rect (half screen resolution; red = contacts, green = casts) and draws, with BlendOp Max, the map's baked prop-shadow cache (StaticPropShadows) and the
    ///    shared blob mesh (GroundShadowBlobs). Overlaps keep the darkest shadow, they never stack.
    /// 2. One quad over the map at sortingOrder GroundOrder + 8 (above the painting and flat decor at + 4, below ground FX at -31000 and every
    ///    y-sorted unit, ring and telegraph) reads the mask by world position and multiplies the ground toward FakeSun.Tint, capped at FakeSun.AlphaCap.
    /// Cost: one mesh rebuild of ~4 vertices per visible blob on the CPU, 2-3 draws into a half-res R8 target and one full-screen multiply quad;
    /// no particles, no lights, one shared material per step. Works on the 2.5D perspective camera too (mask over the visible ground trapezoid's bounds).
    /// Off (`--shadows off`, the --view25d Hydra prototype, missing shader): the old per-unit sprites draw again.
    /// RO3 2.5D maps (FakeSun.Ro3): the static layer is the GPU bake of PropShadowSilhouettes (sprite silhouettes cast along the sun + contact ellipses),
    /// and the composite adds the dapple (sun flecks under canopies) and fades shadows into the fog (globals from View25DLighting).
    /// </summary>
    public class GroundShadowRenderer : MonoBehaviour
    {
        const float Margin = 24f;           // world units of mask beyond the screen edge (blobs half off screen)
        const float MaskResolution2D = 0.5f;  // mask texels per screen pixel
        /// <summary>Sunshore draws its static shadows straight into the mask (SunshoreShadowMeshes): full resolution for a 1-2 px edge (ChatGPT V2.1).</summary>
        static float MaskResolution { get { float o = PerfToggles.MaskRes; return o > 0f ? o : (FakeSun.Sunshore ? 1f : MaskResolution2D); } }
        static readonly int MaskId = Shader.PropertyToID("_GroundShadowMask"), RectId = Shader.PropertyToID("_GroundShadowRect"), TintId = Shader.PropertyToID("_GroundShadowTint"), CastTintId = Shader.PropertyToID("_GroundShadowCastTint");

        Camera cam;
        Material maskMat, staticMat, compositeMat, sunCastMat;
        bool sunMeshes; // Sunshore: static shadows are SunshoreShadowMeshes, drawn each frame
        static readonly int ShadowSrcId = Shader.PropertyToID("_ShadowSrc");
        RenderTexture rt;
        CommandBuffer cb;
        Mesh staticQuad, compositeQuad;
        GameObject composite;
        Texture2D propTex;
        RenderTexture propCast; // RO3 maps: baked silhouettes + contact (replaces propTex as the static layer)
        string bakedMap;
        int bakedVersion;
        bool triedShaders;

        /// <summary>Adds the renderer to the gameplay camera (views only; a server has no camera).</summary>
        public static void Attach(Camera camera)
        {
            if (camera == null || !NetMode.RendersFx || camera.GetComponent<GroundShadowRenderer>() != null) return;
            camera.gameObject.AddComponent<GroundShadowRenderer>();
        }

        void OnEnable() { cam = GetComponent<Camera>(); Camera.onPreCull += PreCull; }

        void OnDisable()
        {
            Camera.onPreCull -= PreCull;
            GroundShadowBlobs.Rebuild(false, new Rect());
            if (composite != null) composite.SetActive(false);
        }

        void OnDestroy()
        {
            if (rt != null) { rt.Release(); Destroy(rt); }
            if (propTex != null) Destroy(propTex);
            ReleaseCast();
            SunshoreShadowMeshes.Release();
            if (composite != null) Destroy(composite);
            if (staticQuad != null) Destroy(staticQuad);
            if (compositeQuad != null) Destroy(compositeQuad);
            if (cb != null) cb.Release();
        }

        bool Ready()
        {
            if (!triedShaders)
            {
                triedShaders = true;
                Shader m = Resources.Load<Shader>("Shaders/GroundShadowMask"), c = Resources.Load<Shader>("Shaders/GroundShadowComposite");
                if (m != null && m.isSupported && c != null && c.isSupported)
                {
                    maskMat = new Material(m) { name = "GroundShadowMask", hideFlags = HideFlags.DontSave };
                    staticMat = new Material(m) { name = "GroundShadowMaskStatic", hideFlags = HideFlags.DontSave };
                    compositeMat = new Material(c) { name = "GroundShadowComposite", hideFlags = HideFlags.DontSave };
                    cb = new CommandBuffer { name = "GroundShadowMask" };
                }
                else Debug.LogWarning("[ZenoniaProto] Ground shadow shaders missing or unsupported: old unit shadows only");
            }
            return maskMat != null && cam != null;
        }

        void PreCull(Camera c)
        {
            if (c != cam) return;
            if (!FakeSun.Enabled || !Ready())
            {
                GroundShadowBlobs.Rebuild(false, new Rect()); // shows the old sprites again (also for units attached while the switch was on)
                if (composite != null && composite.activeSelf) composite.SetActive(false);
                return;
            }
            EnsureMap();
            float halfH = c.orthographicSize, halfW = halfH * c.aspect;
            Rect view;
            if (c.orthographic)
            {
                Vector3 cp = c.transform.position;
                view = new Rect(cp.x - halfW - Margin, cp.y - halfH - Margin, (halfW + Margin) * 2f, (halfH + Margin) * 2f);
            }
            else
            {
                // 2.5D map (View25D): the visible ground is a trapezoid; mask its bounding rect. orthographicSize stays the zoom knob there.
                Rect g = View25DCamera.VisibleGround(c);
                view = new Rect(g.xMin - Margin, g.yMin - Margin, g.width + Margin * 2f, g.height + Margin * 2f);
            }
            int blobs = GroundShadowBlobs.Rebuild(true, view);
            float texelsPerUnit = c.pixelHeight * MaskResolution / (halfH * 2f); // as at the focus; the far edge is coarser, which soft shadows hide
            EnsureTarget(Mathf.CeilToInt(view.width * texelsPerUnit), Mathf.CeilToInt(view.height * texelsPerUnit));

            cb.Clear();
            cb.SetRenderTarget(rt);
            cb.ClearRenderTarget(false, true, Color.clear);
            cb.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(view.xMin, view.xMax, view.yMin, view.yMax, -100f, 100f));
            if ((propTex != null || propCast != null) && !(Map3D.Active && Map3DLighting.OwnShadows)) cb.DrawMesh(staticQuad, Matrix4x4.identity, staticMat, 0, 1); // 3D map: only at Low (no sun shadow of its own)
            if (sunMeshes && !PerfToggles.Off("shadowcasts"))
            {
                if (SunshoreShadowMeshes.Contacts != null) cb.DrawMesh(SunshoreShadowMeshes.Contacts, Matrix4x4.identity, maskMat, 0, 0);
                if (sunCastMat != null)
                    foreach (SunshoreShadowMeshes.Group g in SunshoreShadowMeshes.Casts)
                    {
                        cb.SetGlobalTexture(ShadowSrcId, g.Tex);
                        cb.DrawMesh(g.Mesh, Matrix4x4.identity, sunCastMat, 0, 3);
                    }
            }
            if (blobs > 0) cb.DrawMesh(GroundShadowBlobs.Mesh, Matrix4x4.identity, maskMat, 0, 0);
            GroundShadowBlobs.DrawSilhouettes(cb, maskMat);
            Graphics.ExecuteCommandBuffer(cb);

            Shader.SetGlobalTexture(MaskId, rt);
            Shader.SetGlobalVector(RectId, new Vector4(view.xMin, view.yMin, 1f / view.width, 1f / view.height));
            Color t = FakeSun.Tint;
            compositeMat.SetVector(TintId, new Vector4(t.r, t.g, t.b, FakeSun.AlphaCap)); // per-map colours on this renderer's own material instance, never a global (rules 1a)
            Color ct = FakeSun.CastTint;
            compositeMat.SetVector(CastTintId, new Vector4(ct.r, ct.g, ct.b, 1f));
            if (!composite.activeSelf) composite.SetActive(true);
            DebugTick(blobs, view);
        }

        // Test builds: `--shadow-debug 1` paints the whole mask rect through the composite (does the composite draw at all?), `2` shows the mask as red
        // (is anything written into it?); once a second the blob count, mask size and composite state go to the log. 0 / release: nothing.
        static int debugMode = -1;
        float nextDebugLog;
        void DebugTick(int blobs, Rect view)
        {
            if (debugMode < 0)
            {
                string[] a = System.Environment.GetCommandLineArgs();
                int i = System.Array.IndexOf(a, "--shadow-debug");
                debugMode = !ReleaseBuild.IsRelease && i >= 0 && i + 1 < a.Length ? int.Parse(a[i + 1]) : 0;
                Shader.SetGlobalFloat("_ShadowDebug", debugMode);
            }
            if (debugMode == 0 || Time.unscaledTime < nextDebugLog) return;
            nextDebugLog = Time.unscaledTime + 1f;
            var mr = composite.GetComponent<MeshRenderer>();
            Debug.Log("[ZenoniaProto] ShadowDebug blobs=" + blobs + " view=" + view + " rt=" + (rt != null ? rt.width + "x" + rt.height + " " + rt.format : "null")
                + " composite active=" + composite.activeInHierarchy + " enabled=" + mr.enabled + " order=" + mr.sortingOrder + " layer=" + composite.layer
                + " camMask=" + cam.cullingMask + " bounds=" + mr.bounds + " static=" + (propTex != null) + " cap=" + FakeSun.AlphaCap
                + " tint=" + FakeSun.Tint + " ro3=" + FakeSun.Ro3 + " sunshore=" + FakeSun.Sunshore + " matTint=" + compositeMat.GetVector(TintId) + " profile=" + (FakeSun.Profile != null ? FakeSun.Profile.Name : "none")
                + " fog=" + Shader.GetGlobalVector("_Fog25D") + " dapple=" + Shader.GetGlobalVector("_Dapple25D"));
        }

        /// <summary>Bakes the prop-shadow cache and sizes the map quads when the map (or FakeSun) changed.</summary>
        void EnsureMap()
        {
            IGameMap map = MapRegistry.Current;
            if (map == null || (map.Id == bakedMap && bakedVersion == FakeSun.Version && composite != null && !PropShadowSilhouettes.Lost(propCast))) return;
            bakedMap = map.Id;
            bakedVersion = FakeSun.Version;
            if (propTex != null) Destroy(propTex);
            ReleaseCast();
            float t0 = Time.realtimeSinceStartup;
            SunshoreShadowMeshes.Release();
            sunMeshes = false;
            if (FakeSun.Sunshore)
            {
                // Sunshore V2.1: contacts + lying silhouettes as meshes drawn every frame into the screen-res mask (no 2048-texel bake blur)
                if (sunCastMat == null)
                {
                    Shader bs = Resources.Load<Shader>("Shaders/PropShadowBake");
                    if (bs != null && bs.isSupported) sunCastMat = new Material(bs) { name = "SunshoreCasts", hideFlags = HideFlags.DontSave };
                }
                SunshoreShadowMeshes.Build(map);
                sunMeshes = true;
                propTex = null;
            }
            bool ro3 = FakeSun.SilhouetteCasts && !sunMeshes; // RO3 2.5D maps
            if (!sunMeshes) propTex = StaticPropShadows.Bake(map, ro3); // RO3: contact only, the cast is the silhouettes
            if (ro3)
            {
                propCast = PropShadowSilhouettes.Bake(map, propTex);
                if (propCast == null) { if (propTex != null) Destroy(propTex); propTex = StaticPropShadows.Bake(map); } // no bake shader: ellipse casts
            }
            Debug.Log("[ZenoniaProto] Prop shadows " + map.Id + ": baked in " + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f) + " ms" + (propCast != null ? " (RO3 silhouettes)" : "")
                + (sunMeshes ? " (Sunshore meshes: " + SunshoreShadowMeshes.Casts.Count + " cast groups)" : ""));
            staticMat.mainTexture = propCast != null ? (Texture)propCast : propTex;
            float w = GameConfig.MapW, h = GameConfig.MapH;
            staticQuad = Quad(staticQuad, w, h);
            compositeQuad = Quad(compositeQuad, w, h);
            if (composite == null)
            {
                composite = new GameObject("GroundShadows") { hideFlags = HideFlags.DontSave };
                composite.AddComponent<MeshFilter>();
                var mr = composite.AddComponent<MeshRenderer>();
                mr.sharedMaterial = compositeMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.sortingOrder = GameConfig.GroundOrder + 8;
            }
            composite.GetComponent<MeshFilter>().sharedMesh = compositeQuad;
        }

        /// <summary>World-space quad (0,0)-(w,h), uv 0..1.</summary>
        static Mesh Quad(Mesh m, float w, float h)
        {
            if (m == null) m = new Mesh { name = "GroundShadowQuad", hideFlags = HideFlags.DontSave };
            m.Clear();
            m.vertices = new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, h, 0f), new Vector3(w, h, 0f), new Vector3(w, 0f, 0f) };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        void ReleaseCast()
        {
            if (propCast == null) return;
            propCast.Release();
            Destroy(propCast);
            propCast = null;
        }

        void EnsureTarget(int w, int h)
        {
            w = Mathf.Clamp(w, 32, 2048); h = Mathf.Clamp(h, 32, 2048);
            if (rt != null && Mathf.Abs(rt.width - w) <= 8 && Mathf.Abs(rt.height - h) <= 8) return;
            if (rt != null) { rt.Release(); Destroy(rt); }
            // red = contacts, green = casts (coloured apart on profiled maps, 16/12/2026)
            RenderTextureFormat f = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RG16) ? RenderTextureFormat.RG16 : RenderTextureFormat.ARGB32;
            rt = new RenderTexture(w, h, 0, f) { name = "GroundShadowMask", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            rt.Create();
        }
    }
}
