namespace ZenoniaProto
{
    /// <summary>
    /// Sunshore Beach "Shadow &amp; Grounding V2.1" (ChatGPT in-game reviews 13/12/2026, round 2 values; round-1 file
    /// docs/reference/art-direction/vivid-chibi/sunshore-map/v2/depth-plants/sunshore-depth-ingame-review-v2-chatgpt.txt P0.1 / P0.3):
    /// contact alpha, cast alpha and cast length per object kind, keyed on the sprite name. Length is L/H for standing objects; for flat decals
    /// (shells, starfish, pebbles: <see cref="Spec.Flat"/>) it is the small sideways offset of their footprint in world units (1.2-2.5 px at 720p).
    /// Read by StaticPropShadows (contact) and PropShadowSilhouettes (cast) only on Sunshore (FakeSun.Sunshore).
    /// </summary>
    public static class SunshoreShadowProfile
    {
        public struct Spec
        {
            public float Contact, Cast, Length; public bool Flat;
            public Spec(float contact, float cast, float length, bool flat = false) { Contact = contact; Cast = cast; Length = length; Flat = flat; }
        }

        /// <summary>The V2.0 row of a Sunshore sprite (ssb* plants / palms, ssc* ground cover, ssd* beach decor); false = not a Sunshore sprite.</summary>
        public static bool TryGet(string type, out Spec s)
        {
            string t = type ?? "";
            if (SoftCelDemo.Active && TryGetSoftCel(t, out s)) return true; // `--soft-cel` demo: Shadow & Grounding V3.0
            if (Has(t, "Palm")) s = new Spec(0.52f, 0.46f, 0.55f);
            else if (Has(t, "Umbrella")) s = new Spec(0.48f, 0.43f, 0.62f);
            else if (Has(t, "Chair")) s = new Spec(0.48f, 0.41f, 0.68f);
            else if (Has(t, "ssbBush")) s = new Spec(0.42f, 0.32f, 0.28f);
            else if (Has(t, "BladeGrass") || Has(t, "ssbGrass")) s = new Spec(0.34f, 0.27f, 0.32f);
            else if (Has(t, "Roundleaf")) s = new Spec(0.32f, 0.24f, 0.23f);
            else if (Has(t, "Wildflower") || Has(t, "ssbFlowers")) s = new Spec(0.32f, 0.25f, 0.27f);
            else if (Has(t, "Creeper")) s = new Spec(0.32f, 0.24f, 0.20f);
            // flat sand decals: contact / cast / sideways offset in world units (720p ~3.6 px per unit)
            else if (Has(t, "ShellCream")) s = new Spec(0.35f, 0.12f, 0.33f, true);
            else if (Has(t, "ShellPink")) s = new Spec(0.35f, 0.12f, 0.33f, true);
            else if (Has(t, "ShellSpiral")) s = new Spec(0.40f, 0.18f, 0.56f, true);
            else if (Has(t, "Star")) s = new Spec(0.30f, 0.08f, 0.22f, true);
            else if (Has(t, "Pebbles")) s = new Spec(0.38f, 0.15f, 0.42f, true);
            else { s = default(Spec); return false; }
            return true;
        }

        /// <summary>`--soft-cel` demo (14/12/2026, ChatGPT "Shadow &amp; Grounding V3.0 -> V3.1 after the in-game R1 review", docs/reference/art-direction/soft-cel-demo/soft-cel-demo-plan-chatgpt.txt
        /// section 4): L/H and cast alpha per kind, contact 35-45 %; decals keep their V2.1 rows.</summary>
        static bool TryGetSoftCel(string t, out Spec s)
        {
            if (Has(t, "Palm")) s = new Spec(0.40f, 0.32f, 0.52f);
            else if (Has(t, "Umbrella")) s = new Spec(0.36f, 0.26f, 0.38f);
            else if (Has(t, "Chair")) s = new Spec(0.36f, 0.28f, 0.32f);
            else if (Has(t, "ssbBush")) s = new Spec(0.36f, 0.24f, 0.28f);
            else if (Has(t, "BladeGrass") || Has(t, "ssbGrass") || Has(t, "Wildflower") || Has(t, "ssbFlowers") || Has(t, "Roundleaf") || Has(t, "Creeper")) s = new Spec(0.30f, 0.16f, 0.18f);
            else { s = default(Spec); return false; }
            return true;
        }

        static bool Has(string t, string k) { return t.IndexOf(k, System.StringComparison.Ordinal) >= 0; }
    }
}
