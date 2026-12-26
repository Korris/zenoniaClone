using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill-specific pose sheets of an Astral Kin hero figure (first user: the Battlemage cat, BM01 Arcane Cleave V2.0, ChatGPT plan
    /// docs/reference/art-direction/Astral_Kin_All_Skills/Battlemage/sprites/bm01-arcane-cleave-v2-proposal-chatgpt.txt section 5 / 7).
    /// One JSON per skill (Resources/Data/astral-kin/skill-poses/*.json, written by Tools/cut-astral-kin-skill-poses.py) lists the keyed
    /// ChatGPT sheets, the frame end times (ms from the cast) and per frame / direction (down, right, up; left = right mirrored) the figure's
    /// own box, its foot point and the staff-tip point (sheet pixels, top-left origin).
    /// Playback is driven by the skill timeline, not by the cast lock: the skill FX calls <see cref="Play"/> at its cast frame, the figure asks
    /// <see cref="Frame"/> every draw. The pose clock runs on GameClock (a hit-stop freezes the pose with the blade), frames switch hard
    /// (no cross-fade), and walking / a basic attack / death cancels it.
    /// While a pose plays the figure publishes the staff tip (<see cref="TryStaffTip"/>) as a picture offset from the feet (x = screen right,
    /// y = up, the units ClericLightFx offsets use), interpolated between the pose keys with a Catmull-Rom curve so trails do not jump frame by
    /// frame, and exactly on the drawn crystal at each key.
    /// </summary>
    sealed class AstralKinSkillPoses
    {
#pragma warning disable 0649 // filled by JsonUtility
        // stand (optional, 22/12/2026): this frame's own standPx, overriding the sheet's (ChatGPT draws each facing row at a slightly
        // different scale, and the F8 idle strip comes from an actions sheet whose rows have different idle heights)
        [Serializable] sealed class FrameData { public int sheet; public int[] box; public float[] foot; public float[] tip; public float stand; }
        [Serializable] sealed class SetData { public string skill; public string[] sheets; public float[] standPx; public float[] frameEndMs; public FrameData[] frames;
            public float[] motionMs, motionShift, motionSX, motionSY; } // optional VisualRoot motion (shift in tiles along the aim, scale)
#pragma warning restore 0649

        sealed class PoseSet
        {
            public float[] EndMs;
            public Sprite[] Sprites;   // dir * n + f (dir 0 down, 1 right, 2 up)
            public Vector2[] Tip;      // staff tip in sprite-local units from the feet (right-facing picture)
            public int N;
            public float[] MoMs, MoShift, MoSX, MoSY;
        }

        static readonly Dictionary<HeroController, string> Requests = new Dictionary<HeroController, string>();
        static readonly Dictionary<HeroController, Vector2> Tips = new Dictionary<HeroController, Vector2>();

        readonly Dictionary<string, PoseSet> sets = new Dictionary<string, PoseSet>();
        readonly List<Texture2D> sheets = new List<Texture2D>();
        PoseSet active;
        float age;

        /// <summary>The skill FX asks every figure of `hero` to play the pose set of `skillId` from now (cast frame).</summary>
        public static void Play(HeroController hero, string skillId)
        {
            if ((object)hero == null || string.IsNullOrEmpty(skillId)) return;
            Requests[hero] = skillId;
        }

        /// <summary>Staff tip of `hero`'s skill pose playing now, as a picture offset (units) from its feet. False when no pose plays
        /// (another figure, a remote hero, or the pose ended): callers keep their fixed offset then.</summary>
        public static bool TryStaffTip(HeroController hero, out Vector2 offset)
        {
            offset = Vector2.zero;
            return (object)hero != null && Tips.TryGetValue(hero, out offset);
        }

        /// <summary>Loads the pose sets `dataPaths` (Resources paths of the JSON files). `ppu` / `figureHeight` = the figure's static sprite
        /// scale (a pose of standing height `standPx` sheet pixels is drawn as tall as that static figure).</summary>
        public static AstralKinSkillPoses Load(float ppu, float figureHeight, params string[] dataPaths)
        {
            var p = new AstralKinSkillPoses();
            foreach (string path in dataPaths)
            {
                try
                {
                    var json = Resources.Load<TextAsset>(path);
                    if (json == null) { Debug.LogWarning("[ZenoniaProto] skill poses missing: " + path); continue; }
                    SetData d = JsonUtility.FromJson<SetData>(json.text);
                    PoseSet s = p.Build(d, ppu, figureHeight);
                    if (s != null) p.sets[d.skill] = s;
                }
                catch (Exception e) { Debug.LogWarning("[ZenoniaProto] skill poses " + path + ": " + e.Message); }
            }
            return p.sets.Count > 0 ? p : null;
        }

        PoseSet Build(SetData d, float ppu, float figureHeight)
        {
            if (d == null || d.sheets == null || d.frames == null || d.frameEndMs == null) return null;
            int n = d.frameEndMs.Length;
            if (n == 0 || d.frames.Length != 3 * n) return null;
            var tex = new Texture2D[d.sheets.Length];
            for (int i = 0; i < tex.Length; i++)
            {
                tex[i] = Resources.Load<Texture2D>(d.sheets[i]);
                if (tex[i] == null) { Debug.LogWarning("[ZenoniaProto] skill pose sheet missing: " + d.sheets[i]); return null; }
                sheets.Add(tex[i]);
            }
            var s = new PoseSet { EndMs = d.frameEndMs, N = n, Sprites = new Sprite[3 * n], Tip = new Vector2[3 * n] };
            if (d.motionMs != null && d.motionMs.Length > 1 && d.motionShift != null && d.motionShift.Length == d.motionMs.Length
                && d.motionSX != null && d.motionSX.Length == d.motionMs.Length && d.motionSY != null && d.motionSY.Length == d.motionMs.Length)
            { s.MoMs = d.motionMs; s.MoShift = d.motionShift; s.MoSX = d.motionSX; s.MoSY = d.motionSY; }
            if (d.standPx == null || d.standPx.Length != tex.Length) return null;
            for (int i = 0; i < d.frames.Length; i++)
            {
                FrameData f = d.frames[i];
                int si = Mathf.Clamp(f.sheet, 0, tex.Length - 1);
                Texture2D t = tex[si];
                float scalePpu = ppu * (f.stand > 0f ? f.stand : d.standPx[si]) / figureHeight; // sheet pixels per unit: a standPx-tall pose stands as tall as the static figure
                float x0 = f.box[0], y0 = f.box[1], w = f.box[2] - f.box[0], h = f.box[3] - f.box[1];
                var rect = new Rect(x0, t.height - (y0 + h), w, h);
                var pivot = new Vector2((f.foot[0] - x0) / w, (y0 + h - f.foot[1]) / h);
                s.Sprites[i] = Sprite.Create(t, rect, pivot, scalePpu, 0, SpriteMeshType.FullRect);
                s.Tip[i] = f.tip != null && f.tip.Length == 2 ? new Vector2(f.tip[0] - f.foot[0], f.foot[1] - f.tip[1]) / scalePpu : Vector2.zero;
            }
            return s;
        }

        /// <summary>
        /// The pose frame to draw now, or null when no skill pose plays. `row` = 0 down, 1 right (left = mirrored by the caller), 2 up.
        /// Advances the pose clock; a new request (Play) restarts it; moving / basic attack / death cancels it.
        /// </summary>
        public Sprite Frame(HeroController hero, int row, bool moving)
        {
            string req;
            if (Requests.TryGetValue(hero, out req))
            {
                Requests.Remove(hero);
                PoseSet s;
                if (sets.TryGetValue(req, out s)) { active = s; age = 0f; }
            }
            if (active == null) return null;
            age += GameClock.Dt * 1000f;
            if (moving || hero.IsBasicAttacking || hero.IsDead || age >= active.EndMs[active.N - 1]) { Stop(hero); return null; }
            int f = 0;
            while (f < active.N - 1 && age >= active.EndMs[f]) f++;
            return active.Sprites[row * active.N + f];
        }

        /// <summary>VisualRoot motion of the pose playing now (gameplay root unchanged): `shiftTiles` along the aim, scale x / y. False = none.</summary>
        public bool Motion(out float shiftTiles, out Vector2 scale)
        {
            shiftTiles = 0f; scale = Vector2.one;
            if (active == null || active.MoMs == null) return false;
            shiftTiles = Lerp(active.MoMs, active.MoShift, age);
            scale = new Vector2(Lerp(active.MoMs, active.MoSX, age), Lerp(active.MoMs, active.MoSY, age));
            return true;
        }

        static float Lerp(float[] x, float[] y, float t)
        {
            if (t <= x[0]) return y[0];
            for (int i = 1; i < x.Length; i++)
                if (t < x[i]) return Mathf.Lerp(y[i - 1], y[i], (t - x[i - 1]) / (x[i] - x[i - 1]));
            return y[y.Length - 1];
        }

        /// <summary>Publishes the staff tip for the frame just drawn: `body` = the figure's renderer (its local position / scale / mirror apply).</summary>
        public void PublishTip(HeroController hero, int row, Transform body)
        {
            if (active == null) { Tips.Remove(hero); return; }
            Vector2 local = TipAt(active, row, age);
            Vector3 s = body.lossyScale, lp = body.localPosition;
            Transform parent = body.parent;
            Vector3 ps = parent != null ? parent.lossyScale : Vector3.one;
            Tips[hero] = new Vector2(local.x * s.x + lp.x * ps.x, local.y * Mathf.Abs(s.y) + lp.y * Mathf.Abs(ps.y));
        }

        /// <summary>Catmull-Rom through the tips at each frame's start (key k at the end of frame k-1), clamped at both ends.</summary>
        static Vector2 TipAt(PoseSet s, int row, float ms)
        {
            int n = s.N;
            float start(int k) { return k <= 0 ? 0f : s.EndMs[Mathf.Min(k, n) - 1]; }
            int i = 0;
            while (i < n - 1 && ms >= start(i + 1)) i++;
            if (i >= n - 1) return s.Tip[row * n + n - 1];
            float u = Mathf.Clamp01((ms - start(i)) / Mathf.Max(1f, start(i + 1) - start(i)));
            Vector2 p0 = s.Tip[row * n + Mathf.Max(0, i - 1)], p1 = s.Tip[row * n + i], p2 = s.Tip[row * n + i + 1], p3 = s.Tip[row * n + Mathf.Min(n - 1, i + 2)];
            float u2 = u * u, u3 = u2 * u;
            return 0.5f * (2f * p1 + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
        }

        void Stop(HeroController hero) { active = null; Tips.Remove(hero); }

        public void Release(HeroController hero)
        {
            if ((object)hero != null) { Tips.Remove(hero); Requests.Remove(hero); }
            foreach (PoseSet s in sets.Values) foreach (Sprite sp in s.Sprites) if (sp != null) UnityEngine.Object.Destroy(sp);
            sets.Clear();
        }
    }
}
