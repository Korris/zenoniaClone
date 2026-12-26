using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Layered IDLE DOWN of the Astral Kin Warrior (16/12/2026, style V2.3; Tools/build-astral-kin-idle-down.py writes
    /// Resources/Data/astral-kin/warrior-walk.json `idleDown`). One SHARED body for every race (user: "cắt đầu và đuôi ra" so the
    /// Race button swaps only head + tail) + the race head with its pivot (neck point) on the frame `neck` anchor + the race tail with
    /// its pivot on the frame `hip` anchor, the sword on the frame `hand` at `swordAngle` with the frame's finger overlay over the grip.
    /// Coordinates are idle-frame px (frameW x frameH, top-left origin, figure pivot = bottom centre).
    /// Motion ("Little Hero, Big Sword", ChatGPT design; user 16/12: "đây là 1 game vui nhộn"): `loop` frames play in turn, each `ms`
    /// long, tweening to the next with the frame's `ease` (inout / in / out / back = overshoot / hold); every specialEveryMin..Max s one
    /// of the `specials` plays, taking turns in order. Per frame: head variant (`head`, e.g. "surprised"),
    /// head / tail tilt (`headRot`, `tailRot`, deg, + = counter-clockwise), whole-figure `lean` (deg, + = counter-clockwise) and
    /// `squash` [sx, sy] about the sole (cartoon anticipation / stretch; drawn body frames could not keep the legs identical).
    /// Without `idleDown` data the old whole idle figure is used (AstralKinDemo's sprite).
    /// </summary>
    public sealed partial class AstralKinWalkFigure
    {
        [Serializable] class IdleHead { public string name, sprite; public float[] pivot; }
        [Serializable] class IdleRace { public string race, tailSprite, blinkSprite; public float[] blinkPivot; public float[] tailPivot; public bool tailFront; public IdleHead[] heads; }
        [Serializable] class IdleFrame
        {
            public string body, head, fingers, front, ease, fx, mask; // fx: particle event when this key starts (sneeze / swordImpact, AstralKinIdleFx) // front: part of the body drawn OVER the head (a hand at the mouth)
            public float[] neck, hip, hand, squash;
            public bool rearWalkAtlas;
            public float swordAngle = 235f, headRot, tailRot, lean, ms = 200f;
        }
        [Serializable] class IdleSpecial { public int[] frames; public float weight = 1f; }
        [Serializable] class IdleData
        {
            public float frameW = 372, frameH = 401, specialEveryMin = 6f, specialEveryMax = 12f;
            public IdleFrame[] frames; public IdleRace[] races; public int[] loop, special; public IdleSpecial[] specials;
        }

        IdleData idleData;
        Sprite[] idleBodies, idleFingerSprites, idleFrontSprites;
        SpriteRenderer idleFront;
        Sprite[] idleHeadFrames; // per idle frame: the race head (variant) for that frame
        Sprite idleTail;
        bool idleTailFront;
        int[] idleSeq;           // sequence being played (loop or a special)
        int idleStep, lastSpecial = -1, sameSpecialRun;
        float idleStepLeft, idleStepLength = 1f, idleNextSpecial = -1f;
        bool wasIdle;
        string pendingIdleFx;

        // Idle UP (back view, user 16/12: "làm lại idle top theo màu mới", same V2.3 colours and wide stance as the idle down) uses the same
        // machinery with its own data (`idleUp` in warrior-walk.json): one loaded set per view,
        // swapped into the fields above when the hero turns (0 = down, 1 = up).
        sealed class IdleSet
        {
            public IdleData d; public Sprite lionRear;
            public Sprite[] bodies, fing, front, heads; public Texture2D[] masks;
            public Sprite tail, blink; public bool tailFront;
        }
        readonly IdleSet[] idleSets = new IdleSet[2];
        int idleSetNow = -1;

        bool HasLayeredIdle { get { return idleData != null && idleBodies != null && idleHeadFrames != null; } }

        int[] IdleLoop { get { return idleData.loop != null && idleData.loop.Length > 0 ? idleData.loop : new[] { 0 }; } }

        IdleData IdleSource(int view) { return view == 0 ? data.idleDown : data.idleUp; }

        Sprite lionRearBody;
        static readonly float[] LionRearGrip = { 247f, 275f };
        void LoadIdle(string race)
        {
            for (int v = 0; v < idleSets.Length; v++)
            {
                IdleData d = IdleSource(v);
                idleSets[v] = null;
                if (d == null || d.frames == null || d.frames.Length == 0) continue;
                var set = new IdleSet { d = d, bodies = new Sprite[d.frames.Length], fing = new Sprite[d.frames.Length], front = new Sprite[d.frames.Length], masks = new Texture2D[d.frames.Length] };
                bool ok = true;
                for (int i = 0; i < d.frames.Length && ok; i++)
                {
                    // The turn can move pixels beyond the opaque sprite outline.
                    bool turn = d.specials != null && d.specials.Length > 0 &&
                        d.specials[0].frames != null && Array.IndexOf(d.specials[0].frames, i) >= 0;
                    set.bodies[i] = FrameSprite(d, d.frames[i].body, turn || d.frames[i].rearWalkAtlas);
                    set.fing[i] = FrameSprite(d, d.frames[i].fingers, turn);
                    set.front[i] = FrameSprite(d, d.frames[i].front, turn);
                    set.masks[i] = string.IsNullOrEmpty(d.frames[i].mask) ? null : Resources.Load<Texture2D>(d.frames[i].mask);
                    if (set.bodies[i] == null) { Debug.LogWarning("[ZenoniaProto] astral idle: missing " + d.frames[i].body); ok = false; }
                }
                if (ok && LoadIdleRace(set, race)) idleSets[v] = set;
            }
            idleSetNow = -1;
            UseIdleSet(0);
        }

        /// <summary>Makes view `v`'s idle the active one (fields used by the timeline / renderer). False when that view has no layered idle.</summary>
        bool UseIdleSet(int v)
        {
            IdleSet s = v >= 0 && v < idleSets.Length ? idleSets[v] : null;
            if (s == null) return false;
            if (idleSetNow == v) return true;
            idleSetNow = v;
            idleData = s.d; idleBodies = s.bodies; idleFingerSprites = s.fing; idleFrontSprites = s.front; idleMasks = s.masks;
            idleHeadFrames = s.heads; idleTail = s.tail; idleTailFront = s.tailFront; idleBlinkHead = s.blink;
            idleSeq = IdleLoop; idleStep = 0; idleStepLeft = 0f;
            wasIdle = false; // a turn restarts the idle (breathing pose, first special after 4-6 s)
            return true;
        }

        /// <summary>Head variants + tail of one race for every layered idle view. False (down view unchanged) when the down view lacks it.</summary>
        bool LoadIdleRace(string race)
        {
            bool okDown = false;
            for (int v = 0; v < idleSets.Length; v++)
            {
                if (idleSets[v] == null) continue;
                bool ok = LoadIdleRace(idleSets[v], race);
                if (v == 0) okDown = ok;
            }
            int now = idleSetNow; idleSetNow = -1; UseIdleSet(now < 0 ? 0 : now);
            return okDown;
        }

        bool LoadIdleRace(IdleSet set, string race)
        {
            IdleData d = set.d;
            if (d.races == null) return false;

            IdleRace r = Array.Find(d.races, x => x.race == race);
            if (r == null || r.heads == null || r.heads.Length == 0) return false;
            var heads = new Sprite[d.frames.Length];
            Sprite baseHead = Layer(r.heads[0].sprite, r.heads[0].pivot);
            if (baseHead == null) return false;
            for (int i = 0; i < heads.Length; i++)
            {
                string want = d.frames[i].head;
                IdleHead h = string.IsNullOrEmpty(want) ? null : Array.Find(r.heads, x => x.name == want);
                heads[i] = h != null ? (Layer(h.sprite, h.pivot) ?? baseHead) : baseHead;
            }
            if (d == data.idleUp && race == "lion" && lionRearBody == null)
                lionRearBody = FrameSprite(d, "Sprites/astral-kin/idle/warrior-lion-idle-up-body", true);
            set.lionRear = d == data.idleUp && race == "lion" ? lionRearBody : null;
            set.heads = heads;
            set.tail = Layer(r.tailSprite, r.tailPivot);
            set.tailFront = r.tailFront;
            set.blink = string.IsNullOrEmpty(r.blinkSprite) ? null : Layer(r.blinkSprite, r.blinkPivot);
            return true;
        }

        /// <summary>A full idle-frame PNG with the figure pivot (bottom centre), at the figure's ppu.</summary>
        Sprite FrameSprite(IdleData d, string path, bool fullRect = false)
        {
            if (string.IsNullOrEmpty(path)) return null;
            Texture2D t = LoadArt(path);
            if (fullRect && t != null)
                return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, 0f), ppu * t.width / d.frameW, 0, SpriteMeshType.FullRect);
            return t == null ? null : Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0f), ppu * t.width / d.frameW);
        }

        Vector3 IdleLocal(float[] p) { return new Vector3((p[0] - idleData.frameW * 0.5f) / ppu, (idleData.frameH - p[1]) / ppu, 0f); }

        /// <summary>Weighted random special (none -> -1); the same one at most twice in a row.</summary>
        // capture / dev: --astral-idle-special N forces special N after every main loop (N = -1: never a special), for frame-by-frame review
        static readonly int forcedSpecial = ForcedSpecialArg();
        static int ForcedSpecialArg()
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "--astral-idle-special");
            return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out int n) ? n : -99;
        }

        int PickSpecial()
        {
            IdleSpecial[] s = idleData.specials;
            if (forcedSpecial != -99) return s != null && forcedSpecial >= 0 && forcedSpecial < s.Length ? forcedSpecial : -1;
            if (s == null || s.Length == 0)
                return idleData.special != null && idleData.special.Length > 0 ? -2 : -1; // -2: the single legacy `special`
            // user 16/12: the specials take turns strictly (sword drop, sneeze, sword drop ...), starting with the first one
            return lastSpecial < 0 ? 0 : (lastSpecial + 1) % s.Length;
        }

        /// <summary>Advances the idle timeline (loop, with a random special every few seconds) and returns the frame index to show.</summary>
        int IdleFrameNow(bool justStopped)
        {
            if (justStopped) { idleSeq = IdleLoop; idleStep = 0; idleStepLeft = 0f; idleNextSpecial = Time.time + UnityEngine.Random.Range(4f, 6f); } // user 16/12: first special after 4-6 s of plain breathing
            if (idleNextSpecial < 0f) idleNextSpecial = Time.time + UnityEngine.Random.Range(idleData.specialEveryMin, idleData.specialEveryMax);
            idleStepLeft -= Time.deltaTime * 1000f;
            if (idleStepLeft <= 0f)
            {
                if (idleStepLeft < -1000f) idleStepLeft = 0f; // after a long hitch: do not race through frames
                idleStep++;
                if (idleStep >= idleSeq.Length)
                {
                    idleStep = 0;
                    idleSeq = IdleLoop;
                    if (Time.time >= idleNextSpecial || (forcedSpecial >= 0))
                    {
                        int k = PickSpecial();
                        if (k == -2) idleSeq = idleData.special;
                        else if (k >= 0 && idleData.specials[k].frames != null && idleData.specials[k].frames.Length > 0)
                        {
                            idleSeq = idleData.specials[k].frames;
                            sameSpecialRun = k == lastSpecial ? sameSpecialRun + 1 : 1;
                            lastSpecial = k;
                        }
                        idleNextSpecial = Time.time + UnityEngine.Random.Range(idleData.specialEveryMin, idleData.specialEveryMax);
                    }
                }
                int fi = Mathf.Clamp(idleSeq[idleStep], 0, idleData.frames.Length - 1);
                idleStepLength = Mathf.Max(30f, idleData.frames[fi].ms);
                idleStepLeft += idleStepLength;
                pendingIdleFx = idleData.frames[fi].fx;
            }
            return Mathf.Clamp(idleSeq[idleStep], 0, idleData.frames.Length - 1);
        }

        /// <summary>Data frame index of the idle trick (special) playing now, -1 during the plain loop / walking. The R5 overlay
        /// (MechanicV4IdleTest.Overlay) shows its repainted key poses on THIS timeline, so the sneeze cloud / sword-impact fx fired by
        /// FireIdleFx land at the same moment and spot as the pose (25/12/2026, user: "2 cái trò vui bị lệch").</summary>
        public int IdleTrickFrame
        {
            get { return idleData == null || idleSeq == null || idleSeq == idleData.loop || idleStep >= idleSeq.Length ? -1 : idleSeq[idleStep]; }
        }

        /// <summary>Layered idle motion of this frame, read by the R5 overlay: eased tween 0..1 to the next key, lean (deg CCW),
        /// squash about the soles (x, y incl. breathing), the next key's data frame (-1 = back to the loop).</summary>
        public float IdleTween { get; private set; }
        public float IdleLean { get; private set; }
        public Vector2 IdleSquash { get; private set; } = Vector2.one;
        public int IdleNextTrickFrame { get; private set; } = -1;

        /// <summary>The frame after the current step (next in the sequence; the loop start after the last step).</summary>
        IdleFrame IdleNextFrame()
        {
            int ni = idleStep + 1 < idleSeq.Length ? idleSeq[idleStep + 1] : IdleLoop[0];
            return idleData.frames[Mathf.Clamp(ni, 0, idleData.frames.Length - 1)];
        }

        /// <summary>Cartoon easing of the tween from a frame to the next (t 0..1).</summary>
        static float Ease(string e, float t)
        {
            switch (e)
            {
                case "linear": return t;
                case "in": return t * t * t;
                case "out": { float u = 1f - t; return 1f - u * u * u; }
                case "back": { const float c1 = 1.9f, c3 = c1 + 1f; float u = t - 1f; return 1f + c3 * u * u * u + c1 * u * u; } // overshoot ~12 %
                case "hold": return t < 0.999f ? 0f : 1f;
                default: return Mathf.SmoothStep(0f, 1f, t);
            }
        }

        static float[] Lerp2(float[] a, float[] b, float t, float[] dflt)
        {
            a = a ?? dflt; b = b ?? dflt;
            return a == null || b == null ? a : new[] { Mathf.LerpUnclamped(a[0], b[0], t), Mathf.LerpUnclamped(a[1], b[1], t) };
        }

        /// <summary>The key's particle event (sneeze cloud at the mouth, dust where the sword tip lands), once, after the layers are placed.</summary>
        void FireIdleFx(int order)
        {
            if (string.IsNullOrEmpty(pendingIdleFx)) return;
            string fx = pendingIdleFx;
            pendingIdleFx = null;
            if (!NetFxOk()) return;
            float u = 1f / ppu;
            if (fx == "sneeze")
                AstralKinIdleFx.Sneeze(head.transform.TransformPoint(new Vector3(0f, 14f * u, 0f)), u, order + 10);
            else if (fx == "swordImpact" && sword != null && sword.sprite != null)
            {
                float tip = sword.sprite.bounds.max.y;
                AstralKinIdleFx.SwordImpact(sword.transform.TransformPoint(new Vector3(0f, tip, 0f)), body.transform.parent.position.y, u, order + 10);
                if (idleCalm) CameraFollow.AddTrauma(0.21f); // ~1 px for ~0.12 s (user 16/12: light, short, never in combat)
            }
        }

        static bool NetFxOk() { return true; } // local hero only today (AstralKinDemo draws the local hero); online heroes would gate on NetMode.RendersFx

        // ---- V3.1 natural motion (ChatGPT review 16/12): feet locked, upper body warped about the hip, layers glued to the warp,
        // cloak / fur / mane / tail follow with a lag, breathing, random blinks, camera nudge on the sword impact (calm hero only) ----
        const float IdleBandPx = 46f;            // the bend eases in over this many px above the hip
        Material idleWarpMat, idleHairMat;
        MaterialPropertyBlock idleMpb;
        Texture2D[] idleMasks;
        Sprite idleBlinkHead;
        float leanLag, squashLag, headRotLag, blinkLeft, nextBlinkAt = -1f;
        // xy = weight transfer in pixels (y up), z = rotation in radians, w = hip height.
        Vector4 dropPose;
        static readonly int PDropPose = Shader.PropertyToID("_DropPose");
        static readonly int PFrameSize = Shader.PropertyToID("_IdleFrameSize");

        // Centre each transition on the change of painted pose. Adjacent keys meet at
        // the same midpoint even when one is a short passing pose and the other holds.
        void SetDropPose(IdleFrame cur, IdleFrame next, float phase, float hipY, ref float headAngle)
        {
            IdleFrame prev = idleStep > 0 ? idleData.frames[idleSeq[idleStep - 1]] : cur;
            IdleFrame other = phase < .5f ? prev : next;
            float span = Mathf.Min(85f, .5f * Mathf.Min(cur.ms, other.ms));
            float edge = Mathf.Min(phase, 1f - phase) * cur.ms;
            float mix = .5f * Mathf.Pow(Mathf.Clamp01(1f - edge / Mathf.Max(1f, span)), 2f);
            float dx = (other.neck[0] - cur.neck[0]) * mix;
            headAngle = Mathf.Lerp(cur.headRot, other.headRot, mix);
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(headAngle / 16f));
            float turn = Mathf.Atan2(-dx, hipY - cur.neck[1]);
            dropPose = new Vector4(-5f * weight, -7f * weight, turn, idleData.frameH - hipY);
        }

        Vector3 ApplyDropPose(Vector3 local)
        {
            if (dropPose == Vector4.zero) return local;
            Vector2 v = new Vector2(local.x * ppu, local.y * ppu - dropPose.w);
            float a = dropPose.z * Smooth01(80f, v.y + 20f);
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            Vector2 offset = new Vector2(dropPose.x, dropPose.y) * Smooth01(100f, v.y + 110f);
            v = new Vector2(c*v.x - s*v.y, s*v.x + c*v.y) + offset;
            return new Vector3(v.x, v.y + dropPose.w, 0f) / ppu;
        }
        bool idleCalm = true;
        static readonly int PHip = Shader.PropertyToID("_HipV"), PBand = Shader.PropertyToID("_Band"), PSq = Shader.PropertyToID("_SquashY"),
            PShear = Shader.PropertyToID("_ShearK"), PCape = Shader.PropertyToID("_CapeSway"), PFur = Shader.PropertyToID("_FurSway"),
            PMask = Shader.PropertyToID("_MaskTex"), PSway = Shader.PropertyToID("_Sway"), PCenter = Shader.PropertyToID("_Center"),
            PR0 = Shader.PropertyToID("_R0"), PR1 = Shader.PropertyToID("_R1"), PAspect = Shader.PropertyToID("_Aspect");

        void EnsureIdleMaterials()
        {
            if (idleMpb != null) return;
            idleMpb = new MaterialPropertyBlock();
            Shader w = Resources.Load<Shader>("Shaders/AstralIdleWarp"), h = Resources.Load<Shader>("Shaders/AstralHairSway");
            if (w != null) idleWarpMat = new Material(w) { name = "AstralIdleWarp(instance)" };
            if (h != null) idleHairMat = new Material(h) { name = "AstralHairSway(instance)" };
        }

        /// <summary>Called by the walk code when the hero leaves the idle: plain sprite materials back on the shared renderers.</summary>
        void RestoreIdleMaterials()
        {
            if (idleMpb == null) return;
            foreach (SpriteRenderer r in new[] { body, head, tail, hand, idleFront })
                if (r != null && (r.sharedMaterial == idleWarpMat || r.sharedMaterial == idleHairMat)) { r.sharedMaterial = defaultSpriteMat; r.SetPropertyBlock(null); }
        }
        Material defaultSpriteMat;
        bool wasIdleMats;

        readonly System.Collections.Generic.Dictionary<Sprite, Sprite> inkRects = new System.Collections.Generic.Dictionary<Sprite, Sprite>();
        SpriteRenderer maneInk, coatInk, tailInk;
        static readonly int InkPad = Shader.PropertyToID("_InkPad");

        internal void ClearIdleInk()
        {
            foreach (var rect in inkRects.Values) UnityEngine.Object.Destroy(rect);
            inkRects.Clear();
        }

        void InkBehind(SpriteRenderer source, ref SpriteRenderer ink, int order)
        {
            if (!source.enabled || !source.sprite) return;
            var art = source.sprite;
            Rect r = art.rect;
            if (!inkRects.TryGetValue(art, out Sprite rect))
            {
                var pivot = new Vector2(art.pivot.x / r.width, art.pivot.y / r.height);
                rect = Sprite.Create(art.texture, r, pivot, art.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                rect.hideFlags = HideFlags.DontSave;
                inkRects.Add(art, rect);
            }
            if (!ink) ink = ProceduralSprites.Child(source.transform, "IdleInk", rect);
            ink.sprite = rect;
            ink.enabled = true;
            ink.sortingOrder = order + 1;
            ink.sharedMaterial = source == body ? idleWarpMat : idleHairMat;
            // Pad around the centre of the artwork, not the off-centre neck/hip pivot.
            float pad = 12f * art.pixelsPerUnit / ppu;
            Vector3 grow = new Vector3(2 * pad / r.width, 2 * pad / r.height, 0);
            ink.transform.localScale = Vector3.one + grow;
            ink.transform.localPosition = -Vector3.Scale(rect.bounds.center, grow);
            source.GetPropertyBlock(idleMpb);
            if (source == tail) idleMpb.SetFloat(PSway, 0);
            idleMpb.SetVector(InkPad, new Vector4(pad / r.width, pad / r.height,
                idleData.frameH * art.pixelsPerUnit / (ppu * r.height), source == body ? 0f : 1f));
            ink.SetPropertyBlock(idleMpb);
        }

        static float Smooth01(float e, float x) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x / Mathf.Max(0.001f, e))); }

        /// <summary>Idle-frame point after the upper-body warp (hip row `hipY`, squash `sy` above it, lean deg CCW as a shear), in local units.</summary>
        Vector3 WarpLocal(float[] p, float hipY, float sy, float lean)
        {
            float h = hipY - p[1];
            if (h <= 0f) return IdleLocal(p);
            float w = Smooth01(IdleBandPx, h);
            float h2 = h * Mathf.Lerp(1f, sy, w);
            float x2 = p[0] - Mathf.Tan(lean * Mathf.Deg2Rad) * h2 * w;
            return IdleLocal(new[] { x2, hipY - h2 });
        }

        float WarpWeight(float[] p, float hipY) { return Smooth01(IdleBandPx, hipY - p[1]); }

        void SetWarp(SpriteRenderer r, Texture2D mask, float hipY, float sy, float lean, float capePx, float furPx, bool rearAtlas = false, bool customRear = false)
        {
            if (r == null || idleWarpMat == null) return;
            if (defaultSpriteMat == null) defaultSpriteMat = r.sharedMaterial;
            r.sharedMaterial = idleWarpMat;
            r.GetPropertyBlock(idleMpb);
            idleMpb.SetFloat("_RearAtlas", customRear ? 2f : rearAtlas ? 1f : 0f);
            float W = idleData.frameW, H = idleData.frameH;
            idleMpb.SetFloat(PHip, (H - hipY) / H);
            idleMpb.SetFloat(PBand, IdleBandPx / H);
            idleMpb.SetVector(PDropPose, dropPose);
            idleMpb.SetVector(PFrameSize, new Vector4(W, H, 0f, 0f));
            idleMpb.SetFloat(PSq, sy);
            idleMpb.SetFloat(PShear, -Mathf.Tan(lean * Mathf.Deg2Rad) * H / W);
            idleMpb.SetFloat(PCape, capePx / W);
            idleMpb.SetFloat(PFur, furPx / W);
            idleMpb.SetTexture(PMask, mask != null ? mask : Texture2D.blackTexture);
            r.SetPropertyBlock(idleMpb);
        }

        void SetHairSway(SpriteRenderer r, float swayPx, Vector2 centerUv, float r0, float r1)
        {
            if (r == null || r.sprite == null || idleHairMat == null) return;
            if (defaultSpriteMat == null) defaultSpriteMat = r.sharedMaterial;
            r.sharedMaterial = idleHairMat;
            r.GetPropertyBlock(idleMpb);
            Rect rc = r.sprite.rect;
            idleMpb.SetFloat(PSway, swayPx / rc.width);
            idleMpb.SetVector(PCenter, new Vector4(centerUv.x, centerUv.y, 0f, 0f));
            idleMpb.SetFloat(PR0, r0); idleMpb.SetFloat(PR1, r1);
            idleMpb.SetFloat(PAspect, rc.width / Mathf.Max(1f, rc.height));
            r.SetPropertyBlock(idleMpb);
        }

        /// <summary>Shows the layered idle-down frame: shared body (feet still, upper body warped about the hip), race head + tail glued to the
        /// warped neck / hip anchors, sword + fingers on the warped fist, secondary motion with a lag.</summary>
        void UpdateLayeredIdle(int order, float breathHeight)
        {
            EnsureIdleMaterials();
            wasIdleMats = true;
            int f = IdleFrameNow(!wasIdle);
            if (!wasIdle) { leanLag = 0f; squashLag = 1f; headRotLag = 0f; }
            wasIdle = true;
            IdleFrame cur = idleData.frames[f], nxt = IdleNextFrame();
            float phase = 1f - Mathf.Clamp01(idleStepLeft / idleStepLength);
            float t = Ease(cur.ease, phase);
            float[] one = { 1f, 1f };
            float[] neck = Lerp2(cur.neck, nxt.neck, t, null), hip = Lerp2(cur.hip, nxt.hip, t, null), grip = Lerp2(cur.hand, nxt.hand, t, null);
            Sprite rearBody = idleSets[idleSetNow].lionRear;
            if (rearBody != null) grip = LionRearGrip;
            float[] sq = Lerp2(cur.squash, nxt.squash, t, one);
            float swordAngle = Mathf.LerpUnclamped(cur.swordAngle, nxt.swordAngle, t);
            float headRot = Mathf.LerpUnclamped(cur.headRot, nxt.headRot, t), tailRot = Mathf.LerpUnclamped(cur.tailRot, nxt.tailRot, t);
            float lean = Mathf.LerpUnclamped(cur.lean, nxt.lean, t);
            // for the R5 overlay (MechanicV4IdleTest): the same tween / squash / lean / breathing as these layers ("chuyển cảnh gượng gạo")
            IdleTween = t; IdleLean = lean; IdleSquash = new Vector2(sq[0], sq[1] * (1f + (breathHeight - 1f) * 1.2f));
            IdleNextTrickFrame = idleStep + 1 < idleSeq.Length ? idleSeq[idleStep + 1] : -1;
            float hipY = hip[1];
            dropPose = Vector4.zero;
            if (idleData.specials != null && idleData.specials.Length > 0 && idleSeq == idleData.specials[0].frames)
            {
                SetDropPose(cur, nxt, phase, hipY, ref headRot);
                neck = cur.neck;
                grip = cur.hand;
            }
            // breathing: the chest rises ~1 px every 2.8 s (only the upper body; the frames' squash stays the acting)
            float sy = sq[1] * (1f + (breathHeight - 1f) * 1.2f);
            // lagging followers (critically damped-ish springs): cloak hem, fur collar, mane, tail trail the body
            float dt = Mathf.Min(0.05f, Time.deltaTime), k = 1f - Mathf.Exp(-dt * 7f);
            leanLag += (lean - leanLag) * k; squashLag += (sy - squashLag) * k; headRotLag += (headRot - headRotLag) * (1f - Mathf.Exp(-dt * 9f));
            float tt = Time.time;
            // V3.2 (ChatGPT 16/12: secondary motion too regular): drift each ambient phase by slow noise so the periods vary about +-15 %
            float jit = 1.4f * (Mathf.PerlinNoise(tt * 0.23f, 7.3f) - 0.5f), jit2 = 1.4f * (Mathf.PerlinNoise(tt * 0.19f, 2.1f) - 0.5f);
            float capePx = Mathf.Clamp((leanLag - lean) * 0.9f + (squashLag - sy) * 40f, -6f, 6f) + 0.8f * Mathf.Sin(tt * 1.7f + 2f * jit);
            float furPx = Mathf.Clamp((squashLag - sy) * 30f + (leanLag - lean) * 0.25f, -2f, 2f) + 0.35f * Mathf.Sin(tt * 2.3f + 0.7f);
            float manePx = Mathf.Clamp((headRotLag - headRot) * 0.7f + (leanLag - lean) * 0.5f, -4f, 4f) + 0.7f * Mathf.Sin(tt * 1.3f + 1.1f + 2f * jit2);
            // Follow the eastward palm gust. Only the existing fabric and hair masks move.
            float breeze = VisualPresetManager.Wind;
            capePx += 4.2f * breeze;
            furPx += 1.1f * breeze;
            manePx += 2.6f * breeze;
            Func<float[], Vector3> place = p => ApplyDropPose(WarpLocal(p, hipY, sy, lean));

            if (idleFront == null && body != null) idleFront = ProceduralSprites.Child(body.transform.parent, "IdleFront", null);
            if (idleFront != null)
            {
                idleFront.sprite = Display(idleFrontSprites[f]);
                idleFront.enabled = idleFrontSprites[f] != null;
                idleFront.transform.localPosition = Vector3.zero;
                idleFront.transform.localRotation = Quaternion.identity;
                idleFront.transform.localScale = Vector3.one;
                idleFront.sortingOrder = order + 9;
                SetWarp(idleFront, null, hipY, sy, lean, 0f, 0f);
            }
            body.sprite = Display(rearBody != null ? rearBody : idleBodies[f]);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            body.transform.localScale = cur.rearWalkAtlas
                ? new Vector3(1f, idleData.frameH / (body.sprite.bounds.size.y * ppu), 1f) : Vector3.one;
            body.sortingOrder = order + 4;
            body.enabled = true;
            legs.enabled = false;
            SetWarp(body, idleMasks[f], hipY, sy, lean, capePx, furPx, cur.rearWalkAtlas, rearBody != null);
            // random blink on the plain face (every 2.5-5 s, 110 ms)
            Sprite headSprite = idleHeadFrames[f];
            if (nextBlinkAt < 0f) nextBlinkAt = tt + UnityEngine.Random.Range(2.5f, 5f);
            if (tt >= nextBlinkAt) { blinkLeft = 0.11f; nextBlinkAt = tt + UnityEngine.Random.Range(2.5f, 5f); }
            if (blinkLeft > 0f) { blinkLeft -= Time.deltaTime; if (idleBlinkHead != null && string.IsNullOrEmpty(cur.head)) headSprite = idleBlinkHead; }
            head.sprite = Display(headSprite);
            head.enabled = true;
            float neckW = WarpWeight(neck, hipY);
            head.transform.localPosition = place(neck);
            head.transform.localRotation = Quaternion.Euler(0f, 0f, headRot + lean * neckW);
            // Match the front crown-to-neck distance for each race.
            float headScale = 1f;
            if (cur.rearWalkAtlas && idleSets[0] != null && idleSets[0].heads != null)
            {
                Sprite frontHead = idleSets[0].heads[0];
                headScale = (frontHead.rect.height - frontHead.pivot.y) /
                    Mathf.Max(1f, headSprite.rect.height - headSprite.pivot.y);
            }
            // Use the same rear mane size as the 372 x 401 reference composite.
            if (rearBody != null)
            {

                head.transform.localScale = new Vector3(196f / headSprite.rect.width, 178f / headSprite.rect.height, 1f);
            }
            else head.transform.localScale = Vector3.one * headScale;
            head.sortingOrder = order + 7;
            SetHairSway(head, manePx, new Vector2(0.5f, 0.45f), 0.22f, 0.55f);
            // The cape hides the tail root. Reuse the curved idle tail behind the left edge.
            bool behindCape = rearBody != null && idleSets[0]?.tail != null;
            tail.sprite = Display(behindCape ? idleSets[0].tail : idleTail);
            tail.enabled = tail.sprite != null;
            tail.transform.localPosition = place(hip);
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, tailRot + (leanLag - lean) * 2.2f + SpeciesSway * (0.85f + 0.3f * Mathf.PerlinNoise(tt * 0.31f, 5.5f)) * Mathf.Sin(tt * TailSwayHz * 2f * Mathf.PI + 2.5f * jit));
            tail.transform.localScale = Vector3.one;
            tail.sortingOrder = idleTailFront && !behindCape ? order + 8 : order + 2;
            if (species == "lion" && idleSetNow == 0 && idleWarpMat && idleHairMat)
            {
                InkBehind(body, ref coatInk, order);
                InkBehind(head, ref maneInk, order);
                InkBehind(tail, ref tailInk, order);
            }
            FireIdleFx(order);
            if (sword == null) return;
            bool armed = sword.sprite != null && grip != null && grip.Length >= 2;
            sword.enabled = armed;
            hand.enabled = false;
            if (!armed) return;
            sword.transform.localPosition = place(grip);
            sword.transform.localRotation = Quaternion.Euler(0f, 0f, -CarryAngle(swordAngle) + lean * WarpWeight(grip, hipY));
            sword.sortingOrder = order + (cur.rearWalkAtlas ? 3 : 5);
            if (idleFingerSprites[f] != null)
            {
                hand.sprite = Display(idleFingerSprites[f]);
                hand.transform.localPosition = Vector3.zero;
                hand.transform.localRotation = Quaternion.identity;
                hand.transform.localScale = Vector3.one;
                hand.sortingOrder = order + 6;
                hand.enabled = true;
                SetWarp(hand, null, hipY, sy, lean, 0f, 0f);
            }
        }
    }
}
