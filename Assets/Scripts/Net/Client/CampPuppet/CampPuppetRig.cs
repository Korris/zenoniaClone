using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// A camp hero built from one master painting cut into parts (ChatGPT "Hybrid 2D Puppet", plan section 3). Parts are flat siblings in drawing
    /// order (so an arm can pass in front of the cape while it still follows the torso); the bone tree lives here: each part's pose = its parent's
    /// pose * (rest offset + animated Offset) turned by Angle. Everything is computed from the rest pose every frame (no accumulated drift) and
    /// kept in floats (no pixel snapping). With all Angle / Offset at zero the puppet shows exactly the master painting.
    /// Units: master px, y up, origin = the ground point.
    /// </summary>
    public sealed class CampPuppetRig
    {
        public sealed class Part
        {
            public CampPuppetPartData Data;
            public Part Parent;
            public CampMeshImage Image;
            public Sprite[] Frames;
            /// <summary>Joint in rig space at rest, and the joint relative to the parent's joint.</summary>
            public Vector2 RestPivot, RestLocal;
            /// <summary>Animated, set by the motion code each frame (relative to rest).</summary>
            public float Angle;
            public Vector2 Offset;
            /// <summary>Result of Solve(): pose in rig space.</summary>
            public Vector2 Pos;
            public float WorldAngle;

            public void Frame(int i) { if (Frames != null && Frames.Length > 0) Image.Show(Frames[Mathf.Clamp(i, 0, Frames.Length - 1)]); }
        }

        public RectTransform Root;
        /// <summary>The master's ground point (master px, top-left origin): rig space (0, 0).</summary>
        public float GroundX, GroundY;
        public readonly List<Part> Parts = new List<Part>();
        readonly Dictionary<string, Part> byName = new Dictionary<string, Part>();

        public Part this[string name] { get { Part p; return byName.TryGetValue(name, out p) ? p : null; } }

        /// <summary>Builds the puppet under `parent` with its ground point at `ground` (concept px, y down) scaled so the painted hero is `figure`
        /// concept px tall. Null when the rig or a part PNG is missing (the caller keeps the old sheet).</summary>
        public static CampPuppetRig Build(RectTransform parent, string name, string folder, Vector2 ground, float figure)
        {
            CampPuppetData data = CampPuppetData.Load(folder);
            if (data == null || data.parts == null || data.parts.Length == 0) return null;
            var rig = new CampPuppetRig { GroundX = data.groundX, GroundY = data.groundY };
            var go = new GameObject(name, typeof(RectTransform));
            rig.Root = (RectTransform)go.transform;
            rig.Root.SetParent(parent, false);
            rig.Root.anchorMin = rig.Root.anchorMax = new Vector2(0f, 1f);
            rig.Root.pivot = new Vector2(0.5f, 0.5f);
            rig.Root.sizeDelta = Vector2.zero;
            rig.Root.anchoredPosition = new Vector2(ground.x, -ground.y);
            float s = figure / Mathf.Max(1f, data.figure);
            rig.Root.localScale = new Vector3(s, s, 1f);
            foreach (CampPuppetPartData d in data.parts)
            {
                Part p = rig.MakePart(d, folder, data);
                if (p == null) { Object.Destroy(go); return null; }
            }
            foreach (Part p in rig.Parts)
            {
                p.Parent = string.IsNullOrEmpty(p.Data.parent) ? null : rig[p.Data.parent];
                p.RestLocal = p.Parent != null ? p.RestPivot - p.Parent.RestPivot : p.RestPivot;
            }
            rig.Solve();
            return rig;
        }

        Part MakePart(CampPuppetPartData d, string folder, CampPuppetData data)
        {
            Texture2D tex = Resources.Load<Texture2D>(folder + d.file);
            if (tex == null) { Debug.LogWarning("[ZenoniaProto] missing puppet part " + folder + d.file); return null; }
            int n = Mathf.Max(1, d.frames);
            var frames = new Sprite[n];
            float fw = (float)tex.width / n;
            for (int i = 0; i < n; i++) frames[i] = Sprite.Create(tex, new Rect(i * fw, 0f, fw, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            var go = new GameObject(d.name, typeof(RectTransform), typeof(CanvasRenderer), typeof(CampMeshImage));
            var rt = (RectTransform)go.transform;
            rt.SetParent(Root, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(d.w, d.h);
            rt.pivot = new Vector2((d.pivotX - d.x) / d.w, 1f - (d.pivotY - d.y) / d.h);
            var img = go.GetComponent<CampMeshImage>();
            img.raycastTarget = false;
            img.Sprite = frames[0];
            img.Cols = Mathf.Max(1, d.cols); img.Rows = Mathf.Max(1, d.rows);
            img.TipAxis = new Vector2(d.tipX - d.pivotX, d.pivotY - d.tipY);
            if (img.TipAxis.sqrMagnitude < 1f) img.TipAxis = Vector2.up * d.h;
            if (d.pinX1 > d.pinX0) img.Pin = Rect.MinMaxRect(d.pinX0 - d.pivotX, d.pivotY - d.pinY1, d.pinX1 - d.pivotX, d.pivotY - d.pinY0);
            var p = new Part { Data = d, Image = img, Frames = frames, RestPivot = new Vector2(d.pivotX - data.groundX, data.groundY - d.pivotY) };
            Parts.Add(p);
            byName[d.name] = p;
            return p;
        }

        /// <summary>Forward pass: parents come before children in the bone tree, resolved lazily so drawing order does not matter.</summary>
        public void Solve()
        {
            foreach (Part p in Parts) p.WorldAngle = float.NaN;
            foreach (Part p in Parts) Pose(p);
            foreach (Part p in Parts)
            {
                RectTransform rt = p.Image.rectTransform;
                rt.anchoredPosition = p.Pos;
                rt.localRotation = Quaternion.Euler(0f, 0f, p.WorldAngle);
            }
        }

        void Pose(Part p)
        {
            if (!float.IsNaN(p.WorldAngle)) return;
            if (p.Parent == null) { p.Pos = p.RestLocal + p.Offset; p.WorldAngle = p.Angle; return; }
            Pose(p.Parent);
            p.Pos = p.Parent.Pos + Rotate(p.RestLocal + p.Offset, p.Parent.WorldAngle);
            p.WorldAngle = p.Parent.WorldAngle + p.Angle;
        }

        public static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
