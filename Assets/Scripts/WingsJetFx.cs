using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Engine thrust of jet wings (Mechanic T3 "Astral Overdrive": 2 jet engines + a back reactor), RO3 look (WingsJetFxRo3: Particle System /
    /// mesh / shader). A sprite-based "creative" look was tried 08/12 and dropped by the user the same day (RO3 kept).
    /// </summary>
    public static class WingsJetFx
    {
        /// <summary>One look attached under a wings root. Place runs every frame the wings show; Hide stops it (kept for reuse).</summary>
        public abstract class Handle
        {
            /// <summary>view: painted wings view 0..4 (down, down-right, right, up-right, up); flip: left dirs (right view mirrored);
            /// order: the wings' sorting order; ppu: body pixels per unit; flying: the hero moves (stronger thrust) vs hovers.</summary>
            public abstract void Place(int view, bool flip, int order, float ppu, bool flying);
            public abstract void Hide();
            public string Key;
        }

        /// <summary>True when these wings have engines (only mechanic-t3 for now).</summary>
        public static bool HasJets(string wingsKey) { return wingsKey == "mechanic-t3"; }

        /// <summary>Per frame from HeroLayeredView.PlaceWings: makes / reuses / hides the handle for these wings.</summary>
        public static Handle Place(Handle h, Transform wingRoot, string wingsKey, int view, bool flip, int order, float ppu, bool flying)
        {
            if (!HasJets(wingsKey) || wingRoot == null) { Hide(h); return h; }
            if (h == null || h.Key != wingsKey)
            {
                Hide(h);
                h = WingsJetFxRo3.Attach(wingRoot);
                if (h == null) return null;
                h.Key = wingsKey;
            }
            h.Place(view, flip, order, ppu, flying);
            return h;
        }

        public static void Hide(Handle h) { if (h != null) h.Hide(); }
    }
}
