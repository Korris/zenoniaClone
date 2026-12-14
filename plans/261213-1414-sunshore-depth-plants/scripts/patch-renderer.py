p='D:/zenoniaClone/Assets/Scripts/Shadows/GroundShadowRenderer.cs'
s=open(p,encoding='utf-8').read()
def rep(a,b):
    global s
    assert a in s, a[:60]
    s=s.replace(a,b,1)
rep('''        const float MaskResolution = 0.5f;  // mask texels per screen pixel''','''        const float MaskResolution2D = 0.5f;  // mask texels per screen pixel
        /// <summary>Sunshore draws its static shadows straight into the mask (SunshoreShadowMeshes): full resolution for a 1-2 px edge (ChatGPT V2.1).</summary>
        static float MaskResolution { get { return FakeSun.Sunshore ? 1f : MaskResolution2D; } }''')
rep('''        Material maskMat, staticMat, compositeMat;''','''        Material maskMat, staticMat, compositeMat, sunCastMat;
        bool sunMeshes; // Sunshore: static shadows are SunshoreShadowMeshes, drawn each frame
        static readonly int ShadowSrcId = Shader.PropertyToID("_ShadowSrc");''')
rep('''            if (propTex != null) Destroy(propTex);
            ReleaseCast();
            if (composite != null) Destroy(composite);''','''            if (propTex != null) Destroy(propTex);
            ReleaseCast();
            SunshoreShadowMeshes.Release();
            if (composite != null) Destroy(composite);''')
rep('''            if (blobs > 0) cb.DrawMesh(GroundShadowBlobs.Mesh, Matrix4x4.identity, maskMat, 0, 0);''','''            if (sunMeshes)
            {
                if (SunshoreShadowMeshes.Contacts != null) cb.DrawMesh(SunshoreShadowMeshes.Contacts, Matrix4x4.identity, maskMat, 0, 0);
                if (sunCastMat != null)
                    foreach (SunshoreShadowMeshes.Group g in SunshoreShadowMeshes.Casts)
                    {
                        cb.SetGlobalTexture(ShadowSrcId, g.Tex);
                        cb.DrawMesh(g.Mesh, Matrix4x4.identity, sunCastMat, 0, 3);
                    }
            }
            if (blobs > 0) cb.DrawMesh(GroundShadowBlobs.Mesh, Matrix4x4.identity, maskMat, 0, 0);''')
rep('''            bool ro3 = FakeSun.SilhouetteCasts; // RO3 2.5D maps and Sunshore Beach (13/12)
            propTex = StaticPropShadows.Bake(map, ro3); // contact only, the cast is the silhouettes
            if (ro3)''','''            SunshoreShadowMeshes.Release();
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
            if (ro3)''')
rep('''            Debug.Log("[ZenoniaProto] Prop shadows " + map.Id + ": baked in " + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f) + " ms" + (propCast != null ? " (RO3 silhouettes)" : ""));''','''            Debug.Log("[ZenoniaProto] Prop shadows " + map.Id + ": baked in " + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f) + " ms" + (propCast != null ? " (RO3 silhouettes)" : "")
                + (sunMeshes ? " (Sunshore meshes: " + SunshoreShadowMeshes.Casts.Count + " cast groups)" : ""));''')
open(p,'w',encoding='utf-8').write(s)
print('ok')
