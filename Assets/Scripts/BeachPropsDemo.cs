using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// DEMO (14/12/2026, user: build BOTH Beach 1 prop styles side by side and pick one): `--beach-props a|b` together with `--soft-cel` (dev
    /// builds only) adds ChatGPT's prop set for style A "Cozy Fantasy" (resort beach) or B "Enchanted Storybook" (fairy-tale magic) at the same
    /// spots of Sunshore Beach 1, from Resources/Data/soft-cel/beach-props-{a,b}.json (art: Resources/SoftCel/Sprites/props/beach-{a,b}/,
    /// Tools/build-beach-props.py; plan docs/reference/art-direction/soft-cel-demo/fairy-tale-goal-question-chatgpt.txt). The props are pure
    /// visuals: no collision, no map data (paths, monster fields, server tables unchanged); low ones lie on the ground under every unit, tall
    /// ones are y-sorted by their feet like the villagers, with a soft contact shadow. Optional per prop: a bob (floating spirits / pearls) and
    /// a pulsing soft glow. `hide` removes listed existing map props (B: the shell canopy replaces an umbrella). Without the flags nothing happens.
    /// </summary>
    public sealed class BeachPropsDemo : MonoBehaviour
    {
        [Serializable] class Prop { public string sprite; public float tx, ty, h, bob, bobHz = 0.5f, glow, glowR = 1f, glowHz = 0.25f; public bool flat, flip; }
        [Serializable] class Hide { public string type; public float tx, ty; }
        [Serializable] class Set { public string map = "sunshoreBeach1"; public float heroH = 31f; public Prop[] props; public Hide[] hide; }

        Set data;
        string style;
        Transform built;
        float nextCheck;
        int hideTries;
        Transform[] bobbers;
        Prop[] bobProps;
        SpriteRenderer[] glows;
        Prop[] glowProps;

        /// <summary>Adds the spawner when `--beach-props a|b` is on the command line together with `--soft-cel` (Bootstrap).</summary>
        public static void AttachIfRequested(GameObject root)
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "--beach-props");
            if (ReleaseBuild.IsRelease || i < 0 || i + 1 >= a.Length || !SoftCelDemo.Active) return;
            string s = a[i + 1].Trim().ToLowerInvariant();
            if (s != "a" && s != "b") { Debug.LogWarning("[ZenoniaProto] --beach-props: expected a or b, got " + s); return; }
            root.AddComponent<BeachPropsDemo>().style = s;
        }

        void Start()
        {
            TextAsset ta = Resources.Load<TextAsset>("Data/soft-cel/beach-props-" + style);
            data = ta != null ? JsonUtility.FromJson<Set>(ta.text) : null;
            if (data == null || data.props == null) Debug.LogWarning("[ZenoniaProto] --beach-props: Data/soft-cel/beach-props-" + style + " missing");
            else Debug.Log("[ZenoniaProto] --beach-props " + style + ": " + data.props.Length + " props for " + data.map);
        }

        void Update()
        {
            if (data == null || data.props == null) return;
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 0.5f;
                IGameMap map = MapRegistry.Current;
                bool here = map != null && string.Equals(map.Id, data.map, StringComparison.OrdinalIgnoreCase);
                if (here && built == null) Build();
                else if (!here && built != null) { Destroy(built.gameObject); built = null; hideTries = 0; }
                if (built != null && hideTries < 8) { hideTries++; HideExisting(); } // the map's own props may appear a moment after ours
            }
            if (built == null) return;
            float t = Time.time;
            for (int i = 0; i < bobbers.Length; i++)
            {
                if (bobbers[i] == null) continue;
                Prop p = bobProps[i];
                bobbers[i].localPosition = new Vector3(0f, (0.5f + 0.5f * Mathf.Sin((t * p.bobHz + i * 0.37f) * Mathf.PI * 2f)) * p.bob * data.heroH, 0f);
            }
            for (int i = 0; i < glows.Length; i++)
            {
                if (glows[i] == null) continue;
                Prop p = glowProps[i];
                float k = 0.75f + 0.25f * Mathf.Sin((t * p.glowHz + i * 0.53f) * Mathf.PI * 2f);
                Color c = glows[i].color; c.a = p.glow * k; glows[i].color = c;
            }
        }

        static Vector2 TileFeet(float tx, float ty)
        {
            // same anchor as MapScenery.BuildProp for a 1-wide prop: centre of the tile, bottom edge of its row (rows run south from the top)
            return new Vector2((tx + 0.5f) * GameConfig.TileUnits, GameConfig.MapH - (ty + 1f) * GameConfig.TileUnits);
        }

        void HideExisting()
        {
            if (data.hide == null) return;
            foreach (Hide h in data.hide)
            {
                Vector2 at = TileFeet(h.tx, h.ty);
                foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                {
                    if (sr.gameObject.name != h.type) continue;
                    if (((Vector2)sr.transform.position - at).sqrMagnitude > 16f * 16f) continue;
                    if (sr.enabled) Debug.Log("[ZenoniaProto] --beach-props: hid " + h.type + " at " + h.tx + "," + h.ty);
                    sr.enabled = false;
                }
            }
        }

        void Build()
        {
            built = new GameObject("BeachProps_" + style).transform;
            HideExisting();
            var bob = new System.Collections.Generic.List<Transform>();
            var bobP = new System.Collections.Generic.List<Prop>();
            var glow = new System.Collections.Generic.List<SpriteRenderer>();
            var glowP = new System.Collections.Generic.List<Prop>();
            int made = 0;
            foreach (Prop p in data.props)
            {
                Texture2D tex = Resources.Load<Texture2D>(p.sprite);
                if (tex == null) { Debug.LogWarning("[ZenoniaProto] --beach-props: missing " + p.sprite); continue; }
                Vector2 feet = TileFeet(p.tx, p.ty);
                float worldH = Mathf.Max(0.05f, p.h) * data.heroH;
                float ppu = tex.height / worldH;
                var go = new GameObject("BeachProp_" + System.IO.Path.GetFileName(p.sprite));
                go.transform.SetParent(built, false);
                go.transform.position = new Vector3(feet.x, feet.y, 0f);
                int order = p.flat ? GameConfig.GroundOrder + 4 : GameConfig.OrderBase(feet.y);
                float footW = tex.width / ppu;
                if (!p.flat)
                {
                    SpriteRenderer contact = ProceduralSprites.Child(go.transform, "Contact", ProceduralSprites.Shadow());
                    contact.transform.localScale = new Vector3(Mathf.Clamp(footW * 0.62f, 4f, 60f), Mathf.Clamp(footW * 0.22f, 2f, 20f), 1f);
                    contact.color = new Color(0.38f, 0.25f, 0.29f, 0.25f);
                    contact.sortingOrder = order;
                }
                Transform holder = go.transform;
                if (p.bob > 0f)
                {
                    holder = new GameObject("Bob").transform;
                    holder.SetParent(go.transform, false);
                    bob.Add(holder); bobP.Add(p);
                }
                SpriteRenderer body = ProceduralSprites.Child(holder, "Body", Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), ppu));
                body.flipX = p.flip;
                body.sortingOrder = p.flat ? order : order + 3;
                if (p.glow > 0f)
                {
                    SpriteRenderer g = ProceduralSprites.Child(holder, "Glow", ProceduralSprites.Shadow());
                    float r = p.glowR * data.heroH;
                    g.transform.localPosition = new Vector3(0f, worldH * 0.55f, 0f);
                    g.transform.localScale = new Vector3(r * 2f, r * 2f, 1f);
                    g.color = new Color(1f, 0.93f, 0.72f, p.glow);
                    g.sortingOrder = body.sortingOrder + 1;
                    glow.Add(g); glowP.Add(p);
                }
                made++;
            }
            bobbers = bob.ToArray(); bobProps = bobP.ToArray(); glows = glow.ToArray(); glowProps = glowP.ToArray();
            Debug.Log("[ZenoniaProto] --beach-props " + style + ": built " + made + " props");
        }
    }
}
