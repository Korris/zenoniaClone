using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Seated rider for the non-Warrior animal figures (mechanic-rabbit, battlemage-cat, archer-fox, cleric-deer) on ANY mount (24/12/2026).
    /// Art: Sprites/astral-kin/ride/&lt;figure&gt;-seated.png, a 2 x 2 sheet of whole seated characters (head, ears, tail, legs astride, weapons stowed):
    /// TL = facing down, TR = up (back), BL = left, BR = right (= mount sheet rows 0..3). Numbers per figure live in
    /// Data/astral-kin/ride/seated-riders.json (cell size, scale, seat point per cell). A missing sheet = no helper = today's behaviour
    /// (the figure keeps walking on the ground, the mount stays hidden, AstralKinDemo.LateUpdate).
    /// The seat comes from HeroRenderer.AnimalSeat (the displayed saddle frame); the sprite sorts at order + 4, between MountBack and MountFront
    /// (the same layer the Warrior's seated body uses). The figure's own renderers are hidden while it sits and given back on dismount.
    /// </summary>
    internal sealed class AstralSeatedRider
    {
        const string Dir = "Sprites/astral-kin/ride/", TableAsset = "Data/astral-kin/ride/seated-riders";

        [Serializable] class Pt { public float x, y; }
        [Serializable] class Entry { public string figure; public float cell = 627f, scale = 0.47f; public Pt[] seat; }  // seat: 4 points (down, up, left, right), px in the reference cell, y down
        [Serializable] class Table { public Entry[] riders; }

        static Table table;
        static readonly Dictionary<string, bool> Exist = new Dictionary<string, bool>();

        readonly SpriteRenderer sr;
        readonly Sprite[] cells = new Sprite[4];
        readonly Transform root;
        readonly SpriteRenderer keep;                 // the figure's ground shadow stays managed by the caller
        readonly List<Renderer> hidden = new List<Renderer>(), scratch = new List<Renderer>();

        /// <summary>True when the seated sheet of `figure` is in Resources (cached; the Warrior has its own path).</summary>
        public static bool Exists(string figure)
        {
            if (string.IsNullOrEmpty(figure)) return false;
            bool ok;
            if (!Exist.TryGetValue(figure, out ok)) Exist[figure] = ok = Resources.Load<Texture2D>(Dir + figure + "-seated") != null;
            return ok;
        }

        /// <summary>The helper for `figure` drawn under `root` (scale: world units per art pixel = 1 / ppu, ppu = the figure's), or null without art.</summary>
        public static AstralSeatedRider TryCreate(string figure, Transform root, float ppu, SpriteRenderer shadow)
        {
            if (!Exists(figure)) return null;
            var art = Resources.Load<Texture2D>(Dir + figure + "-seated");
            if (art == null) return null;
            if (table == null)
            {
                TextAsset ta = Resources.Load<TextAsset>(TableAsset);
                table = ta != null ? JsonUtility.FromJson<Table>(ta.text) : null;
                if (table == null) table = new Table();
            }
            Entry e = null;
            if (table.riders != null) foreach (Entry x in table.riders) if (x != null && x.figure == figure) { e = x; break; }
            if (e == null) e = new Entry { figure = figure };
            var r = new AstralSeatedRider(root, shadow);
            float k = art.width / (2f * e.cell);                     // texture px per reference px (the sheet may be saved at a smaller size)
            float cellPx = e.cell * k;
            for (int row = 0; row < 4; row++)
            {
                Pt p = e.seat != null && row < e.seat.Length && e.seat[row] != null ? e.seat[row] : new Pt { x = e.cell * 0.5f, y = e.cell * 0.62f };
                float cx = (row % 2) * cellPx, cyTop = (row / 2) * cellPx;   // cell origin from the top left
                r.cells[row] = Sprite.Create(art, new Rect(cx, art.height - cyTop - cellPx, cellPx, cellPx),
                    new Vector2(p.x * k / cellPx, 1f - p.y * k / cellPx), ppu * k / Mathf.Max(0.01f, e.scale), 0, SpriteMeshType.FullRect);
            }
            return r;
        }

        AstralSeatedRider(Transform root, SpriteRenderer shadow)
        {
            this.root = root;
            keep = shadow;
            sr = ProceduralSprites.Child(root, "SeatedRider", null);
            sr.enabled = false;
        }

        /// <summary>Per frame while the hero rides: true = the seated sprite is drawn (the caller skips its walking figure). False = on foot or no saddle yet.</summary>
        public bool Draw(HeroController me, int order)
        {
            int row; Vector2 seat;
            if (me.Riding == null || me.IsDead || me.View == null || !me.View.AnimalSeat(MountSet.For(me.Riding), out row, out seat)) { Hide(); return false; }
            root.GetComponentsInChildren<Renderer>(true, scratch);
            foreach (Renderer r in scratch)
            {
                if (!r.enabled || r == sr || r == keep) continue;
                hidden.Add(r);
                r.enabled = false;
            }
            Vector3 p = root.InverseTransformPoint(seat);
            p.z = 0f;
            sr.transform.localPosition = p;
            sr.sprite = cells[row];
            sr.sortingOrder = order + 4;
            sr.enabled = true;
            return true;
        }

        /// <summary>Back to the walking figure: gives the hidden renderers back.</summary>
        public void Hide()
        {
            if (sr != null) sr.enabled = false;
            if (hidden.Count == 0) return;
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
            hidden.Clear();
        }

        public void Release()
        {
            Hide();
            foreach (Sprite s in cells) if (s != null) UnityEngine.Object.Destroy(s);
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }
    }
}
