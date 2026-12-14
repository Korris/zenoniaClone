using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// TEST PATH (14/12/2026, `--astral-hero warrior-lion|warrior-rabbit|warrior-fox`): the local hero drawn as the layered Astral Kin Warrior
    /// walk (Tools/build-astral-kin-walk.py, Resources/Data/astral-kin/warrior-walk.json `dirList`): one shared body sheet per direction
    /// (4 x 2 frames of cellW x cellH, feet centre at feetX, sole on soleRow) + the race head placed with its pivot on the frame's neck anchor
    /// + the race tail placed with its pivot on the frame's hip anchor (behind the body, in front when `tailFront`), tail swayed by code.
    /// 4 directions only (user 14/12): diagonals take left / right. Standing: facing down = the approved idle-down figure; other directions
    /// have no idle art yet, so they stand on walk frame F2 (weight frame). Sizes / sorting / shadows are those of AstralKinDemo's figure.
    /// The real hero pipeline (HeroLayered) should absorb this later.
    /// </summary>
    public sealed partial class AstralKinWalkFigure
    {
        [Serializable] class RaceLayer { public string race, headSprite, tailSprite; public float[] headPivot, tailPivot; public float headDx; public bool tailFront; }
        [Serializable] class Frame { public float[] neck, hip; }
        [Serializable] class Dir { public string dir, body; public Frame[] frames; public RaceLayer[] races; }
        [Serializable] class Data { public float cellW = 420, cellH = 470, feetX = 210, soleRow = 460, frameMs = 80, strideCellPx = 370; public Dir[] dirList; public SwordData sword; }

        const float TailSwayDeg = 4f, TailSwayHz = 0.42f;
        static readonly string[] DirOrder = { "down", "up", "left", "right" }; // sim facing order: 0 down, 1 up, 2 left, 3 right

        readonly Data data;
        readonly float ppu;
        readonly Sprite[][] bodies = new Sprite[4][];
        readonly Sprite[] heads = new Sprite[4], tails = new Sprite[4];
        readonly bool[] tailFront = new bool[4];
        readonly Frame[][] frames = new Frame[4][];
        Sprite idleDown;
        SpriteRenderer body, head, tail;
        float walkDist, lastMoved = -9f; // world units walked this cycle run: frames follow the feet, not the clock (no foot sliding)
        Vector2 lastFeet;
        const float StopAfter = 0.12f; // s without movement before standing: per-frame position jitter must not restart the cycle

        AstralKinWalkFigure(Data d, float ppu, string race, Sprite idleDown)
        {
            data = d; this.ppu = ppu; this.idleDown = idleDown;
            foreach (Dir dir in d.dirList)
            {
                int i = Array.IndexOf(DirOrder, dir.dir);
                Texture2D tex = Resources.Load<Texture2D>(dir.body);
                if (i < 0 || tex == null || dir.frames == null) continue;
                float k = tex.width / (d.cellW * 4f); // import may shrink the sheet: keep cell px units
                bodies[i] = new Sprite[dir.frames.Length];
                for (int f = 0; f < dir.frames.Length; f++)
                {
                    var r = new Rect((f % 4) * d.cellW * k, tex.height - (f / 4 + 1) * d.cellH * k, d.cellW * k, d.cellH * k);
                    bodies[i][f] = Sprite.Create(tex, r, new Vector2(d.feetX / d.cellW, (d.cellH - d.soleRow) / d.cellH), ppu * k);
                }
                frames[i] = dir.frames;
            }
            LoadRace(race);
            LoadSword(race);
        }

        /// <summary>Head + tail layers of one race for the 4 directions. False (and nothing changed) when any is missing.</summary>
        bool LoadRace(string race)
        {
            var h = new Sprite[4]; var t = new Sprite[4]; var front = new bool[4];
            foreach (Dir dir in data.dirList)
            {
                int i = Array.IndexOf(DirOrder, dir.dir);
                RaceLayer rl = i < 0 || dir.races == null ? null : Array.Find(dir.races, x => x.race == race);
                if (rl == null) return false;
                h[i] = Layer(rl.headSprite, rl.headPivot);
                t[i] = Layer(rl.tailSprite, rl.tailPivot);
                front[i] = rl.tailFront;
            }
            for (int i = 0; i < 4; i++) if (h[i] == null) return false;
            Array.Copy(h, heads, 4); Array.Copy(t, tails, 4); Array.Copy(front, tailFront, 4);
            return true;
        }

        /// <summary>Race switch in place (AstralKinRaceButton): new head / tail layers + idle-down figure, walk state kept.</summary>
        public bool SetRace(string race, Sprite newIdleDown)
        {
            if (!LoadRace(race)) return false;
            if (newIdleDown != null) idleDown = newIdleDown;
            SetSwordRace(race);
            return true;
        }

        Sprite Layer(string path, float[] pivot)
        {
            Texture2D t = Resources.Load<Texture2D>(path);
            if (t == null || pivot == null || pivot.Length < 2) return null;
            // layer PNGs are < 2048 px, so they import at full size: pivot in their own pixels (top-left origin in the json)
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(pivot[0] / t.width, 1f - pivot[1] / t.height), ppu);
        }

        /// <summary>Null when the walk data or the race layers are missing (caller keeps the plain idle figure).</summary>
        public static AstralKinWalkFigure TryCreate(string figure, float ppu, Sprite idleDown)
        {
            if (figure == null || !figure.StartsWith("warrior-")) return null;
            TextAsset ta = Resources.Load<TextAsset>("Data/astral-kin/warrior-walk");
            Data d = ta != null ? JsonUtility.FromJson<Data>(ta.text) : null;
            if (d == null || d.dirList == null || d.dirList.Length == 0) return null;
            var w = new AstralKinWalkFigure(d, ppu, figure.Substring("warrior-".Length), idleDown);
            for (int i = 0; i < 4; i++) if (w.bodies[i] == null || w.heads[i] == null) { Debug.LogWarning("[ZenoniaProto] --astral-hero: walk layers missing for " + figure + " " + DirOrder[i]); return null; }
            return w;
        }

        /// <summary>Creates the three layer renderers under the figure root (the root already holds Shadow / Contact / Body).</summary>
        public void Attach(SpriteRenderer bodyRenderer)
        {
            body = bodyRenderer;
            Transform root = bodyRenderer.transform.parent;
            head = ProceduralSprites.Child(root, "Head", heads[0]);
            tail = ProceduralSprites.Child(root, "Tail", tails[0]);
            AttachSword(root);
        }

        /// <summary>Per frame: 4-way facing from the hero's view direction, frame from walk time, layers on the frame anchors.</summary>
        public void Update(HeroController me, bool moving, bool dead, int order)
        {
            int v = me.ViewDir8; // 0 down, 1 down-right, 2 right, 3 up-right, 4 up, 5 up-left, 6 left, 7 down-left
            int d = v == 0 ? 0 : v == 4 ? 1 : (v >= 5 ? 2 : 3);
            Vector2 feet = me.Position;
            if (lastFeet == Vector2.zero) lastFeet = feet;
            walkDist += Mathf.Min((feet - lastFeet).magnitude, 8f); // clamp teleports / map changes
            lastFeet = feet;
            if (moving) lastMoved = Time.time;
            moving = Time.time - lastMoved < StopAfter;
            if (!moving) walkDist = 0f;
            int n = bodies[d].Length;
            bool standingDown = !moving && d == 0 && idleDown != null;
            // one 8-frame cycle = two steps = strideCellPx (foot-to-foot at contact x 2, measured on the side views) in world units
            int f = moving ? Mathf.FloorToInt(walkDist / (data.strideCellPx / ppu) * n) % n : 1; // stand on F2 (weight frame) when no idle art
            body.flipX = false;
            body.transform.localPosition = Vector3.zero;
            body.sprite = standingDown ? idleDown : bodies[d][f];
            head.enabled = tail.enabled = !dead && !standingDown; // the idle-down figure already has its head and tail
            body.enabled = !dead;
            body.sortingOrder = order + 4; // 0 shadow, 1 contact, 2 tail behind, 3 sword behind, 4 body, 5 sword front, 6 fingers, 7 head, 8 tail front
            UpdateSword(d, f, moving, standingDown, dead, order);
            if (standingDown) return;
            Frame fr = frames[d][f];
            head.sprite = heads[d];
            head.transform.localPosition = Local(fr.neck);
            head.sortingOrder = order + 7;
            tail.sprite = tails[d];
            tail.transform.localPosition = Local(fr.hip);
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, TailSwayDeg * Mathf.Sin(Time.time * TailSwayHz * 2f * Mathf.PI));
            tail.sortingOrder = tailFront[d] ? order + 8 : order + 2;
        }

        Vector3 Local(float[] p) { return new Vector3((p[0] - data.feetX) / ppu, (data.soleRow - p[1]) / ppu, 0f); }
    }
}
