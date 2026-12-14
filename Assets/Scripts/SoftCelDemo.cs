using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// DEMO SWITCH (14/12/2026, user: "Vivid Chibi Fantasy — Soft Cel V2.0" demo on Beach 1, idle-down only; ChatGPT art director,
    /// docs/reference/art-direction/soft-cel-demo/). `--soft-cel` (never in a release build) swaps textures for their soft-cel twins:
    /// SpriteSheet.TryLoad first looks for Resources/SoftCel/&lt;same path&gt; (Beach 1 ground chunks + minimap, Sunshore plants / chairs /
    /// umbrellas, ground-cover atlas, the four Beach 1 monster idle sheets), the Warrior draws the test skin "greatsword-soft-cel" (idle-down
    /// redraw). Only the idle-DOWN cells are redrawn: every other dir / anim keeps the current art (ChatGPT's call). Without the flag
    /// nothing changes: the approved art is untouched. Built by Tools/build-soft-cel-demo.py.
    /// </summary>
    public static class SoftCelDemo
    {
        public const string Root = "SoftCel/";
        public const string WarriorSkin = "greatsword-soft-cel";
        static int active = -1;
        static readonly Dictionary<string, bool> has = new Dictionary<string, bool>();

        /// <summary>True when the game was started with `--soft-cel` (dev builds only).</summary>
        public static bool Active
        {
            get
            {
                if (active < 0) active = !ReleaseBuild.IsRelease && Array.IndexOf(Environment.GetCommandLineArgs(), "--soft-cel") >= 0 ? 1 : 0;
                return active == 1;
            }
        }

        /// <summary>The path to load for `resourcePath`: its SoftCel twin when the demo is on and the twin exists, else the path itself.</summary>
        public static string Resolve(string resourcePath)
        {
            if (!Active || string.IsNullOrEmpty(resourcePath) || resourcePath.StartsWith(Root)) return resourcePath;
            bool ok;
            if (!has.TryGetValue(resourcePath, out ok)) has[resourcePath] = ok = Resources.Load<Texture2D>(Root + resourcePath) != null;
            return ok ? Root + resourcePath : resourcePath;
        }
    }
}
