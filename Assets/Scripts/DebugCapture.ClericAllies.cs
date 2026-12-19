using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Capture flags for the Cleric party skills (offline only, capture runs never save):
    ///   --dead-allies N   N fallen party allies lying round the hero inside Divine Ascension's 5 tiles (DevHoldDeath, like DevReviveKey)
    ///   --afflict         two living party allies next to the hero, poisoned for 30 s (and the hero too), for Purification's chains
    /// </summary>
    public partial class DebugCapture
    {
        static void DebugClericAllies(HeroController hero)
        {
            string[] a = Environment.GetCommandLineArgs();
            if (!NetMode.IsOffline || GameSession.Instance == null) return;
            string dead = Arg(a, "--dead-allies");
            if (dead != null)
            {
                int n = int.Parse(dead);
                HeroClass[] classes = { HeroClass.Warrior, HeroClass.Archer };
                for (int i = 0; i < n; i++)
                {
                    float ang = Mathf.PI * (1.15f + .7f * i / Mathf.Max(1, n - 1)) + (n == 1 ? .35f : 0f);
                    Vector2 at = hero.Position + new Vector2(Mathf.Cos(ang) * 40f, Mathf.Sin(ang) * 22f - 4f);
                    HeroController h = GameSession.Instance.SpawnPartyMember(classes[i % 2], at, i % 4);
                    h.AiHeld = k => false;
                    h.AiPressed = k => false;
                    h.DevHoldDeath = true;
                    h.TakeDamage(999999);
                }
            }
            if (Array.IndexOf(a, "--afflict") < 0) return;
            HeroClass[] mates = { HeroClass.Warrior, HeroClass.Archer };
            for (int i = 0; i < 2; i++)
            {
                HeroController h = GameSession.Instance.SpawnPartyMember(mates[i], hero.Position + new Vector2(i == 0 ? -30f : 30f, -6f), i == 0 ? 3 : 2);
                h.AiHeld = k => false;
                h.AiPressed = k => false;
                h.DebugPoison(30000f);
            }
            hero.DebugPoison(30000f);
        }
    }
}
