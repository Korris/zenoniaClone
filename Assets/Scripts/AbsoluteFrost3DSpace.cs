using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Ground frame of Absolute Frost 3D (WizardAbsoluteFrost3DFx, 10/12/2026): every real 3D piece of the skill (crystal meshes, mesh-shard
    /// particles, mist, ground decal mesh) is authored in ONE local frame: x = screen right, y = ground north, z = DOWN (up = -z, like Map3D).
    ///  - 2.5D / 3D maps (ClericLightFx.Deep): the frame IS the world (ground on z = 0, up = -z): the tilted perspective camera sees real 3D.
    ///  - flat 2D view (orthographic camera looking down +z, ground drawn with y squashed by ClericLightFx.Squash 0.7, heights 1:1): the frame is
    ///    turned about x by acos(0.7) so ground y shows x0.7 and height x0.714 (local z scaled x1.4 -> heights 1:1), then the whole frame is
    ///    squashed x0.2 on world z and pushed to z = +16, so its depth stays inside the camera clip range (camera z -10, near 0.1, far 50)
    ///    and behind the sprites (z 0). Nothing here writes or tests depth: draw order is the sortingOrder y-sort like every sprite.
    /// The crystals and particles are lit in this frame with a fixed virtual camera / key light, so they look the same on both views.
    /// </summary>
    public static class AbsoluteFrost3DSpace
    {
        /// <summary>Turn of the flat-view frame: cos = ClericLightFx.Squash.</summary>
        public static readonly float FlatTiltDeg = Mathf.Acos(ClericLightFx.Squash) * Mathf.Rad2Deg;
        const float FlatDepthSquash = 0.2f, FlatDepthPush = 16f;

        /// <summary>Height gain on the flat view so a height of h units shows h units up the screen (1 / sin of the tilt).</summary>
        public static float FlatHeightGain { get { return 1f / Mathf.Sin(FlatTiltDeg * Mathf.Deg2Rad); } }

        /// <summary>Local point of the frame: ground offset (x, north) and height above the ground.</summary>
        public static Vector3 P(float x, float north, float height) { return new Vector3(x, north, -height); }

        /// <summary>
        /// A frame anchored on the ground point `feet`, parented under `parent` (a ClericLightFx host: map-change clear + lifetime). Returns the
        /// transform whose LOCAL space is the frame (children placed with P()).
        /// </summary>
        public static Transform Create(Transform parent, Vector2 feet, string name)
        {
            bool deep = ClericLightFx.Deep;
            var root = new GameObject("AF3D_" + name).transform;
            root.SetParent(parent, false);
            root.position = new Vector3(feet.x, feet.y, deep ? 0f : FlatDepthPush);
            root.rotation = Quaternion.identity;
            root.localScale = deep ? Vector3.one : new Vector3(1f, 1f, FlatDepthSquash);
            var g = new GameObject("G").transform;
            g.SetParent(root, false);
            if (!deep)
            {
                g.localRotation = Quaternion.Euler(FlatTiltDeg, 0f, 0f);
                g.localScale = new Vector3(1f, 1f, FlatHeightGain);
            }
            return g;
        }

        /// <summary>Direction toward the camera in frame space (lighting / fresnel): the real camera on the 2.5D maps, the virtual 58 deg camera
        /// of the flat view otherwise (frame turned back from the screen normal).</summary>
        public static Vector3 ViewDir()
        {
            if (ClericLightFx.Deep)
            {
                Camera cam = Camera.main;
                return cam != null ? -cam.transform.forward : new Vector3(0f, -0.53f, -0.85f);
            }
            float b = FlatTiltDeg * Mathf.Deg2Rad;
            return new Vector3(0f, -Mathf.Sin(b), -Mathf.Cos(b));
        }

        /// <summary>Key light direction (toward the light) in frame space: upper left of the screen, a bit south, high.</summary>
        public static Vector3 KeyDir()
        {
            Vector3 v = ViewDir();
            Vector3 k = new Vector3(-0.55f, 0f, 0f) + v * 0.35f + new Vector3(0f, 0f, -0.75f);
            return k.normalized;
        }

        /// <summary>Ground height (units, up positive) at world ground point `p`: the terrain on a 3D map (Map3D height field), else 0.</summary>
        public static float GroundHeight(Vector2 p)
        {
            if (!Map3D.Active || MapRegistry.Current == null) return 0f;
            Map3DHeightField hf = Map3DHeightField.For(MapRegistry.Current);
            if (hf == null) return 0f;
            float tx = p.x / Map3D.M, ty = (GameConfig.MapH - p.y) / Map3D.M;
            return hf.HeightAt(tx, ty) * Map3D.M;
        }

        /// <summary>World y of a frame ground point (sorting): the north offset is drawn x0.7 on the flat view.</summary>
        public static float WorldY(Vector2 feet, float north) { return feet.y + north * (ClericLightFx.Deep ? 1f : ClericLightFx.Squash); }

        /// <summary>World point of a frame ground offset (monster queries, particles on the flat view use the squashed ellipse like the 2D rings).</summary>
        public static Vector2 WorldGround(Vector2 feet, float x, float north) { return new Vector2(feet.x + x, WorldY(feet, north)); }
    }
}
