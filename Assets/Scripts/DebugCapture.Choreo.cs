using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    public partial class DebugCapture
    {
        string choreoArg;

        /// <summary>One scripted cast of the choreography video: who casts which tree skill, where the monster group stands (units ahead of the hero, spread radius), how long to hold.</summary>
        struct ChoreoShot { public HeroClass Cls; public string Skill; public float Ahead, Spread, Hold; public int Count; public bool Line; public float BreakAt; }

        static readonly ChoreoShot[] ChoreoShots =
        {
            new ChoreoShot { Cls = HeroClass.Warrior, Skill = "Power Slash", Ahead = 28f, Spread = 16f, Count = 4, Hold = 1.4f },
            new ChoreoShot { Cls = HeroClass.Warrior, Skill = "Whirlwind", Ahead = 0f, Spread = 30f, Count = 5, Hold = 1.6f },
            new ChoreoShot { Cls = HeroClass.Warrior, Skill = "Flame Cleave", Ahead = 28f, Spread = 16f, Count = 4, Hold = 1.4f },
            new ChoreoShot { Cls = HeroClass.Warrior, Skill = "Charging Strike", Ahead = 56f, Spread = 12f, Count = 3, Line = true, Hold = 1.4f },
            new ChoreoShot { Cls = HeroClass.Warrior, Skill = "Earth Break", Ahead = 36f, Spread = 22f, Count = 5, Hold = 3.4f },
            new ChoreoShot { Cls = HeroClass.Warrior, Skill = "Blade Cyclone", Ahead = 0f, Spread = 34f, Count = 6, Hold = 3.4f },
            new ChoreoShot { Cls = HeroClass.Warrior, Skill = "Inferno Crash", Ahead = 64f, Spread = 30f, Count = 6, Hold = 2.6f },
            new ChoreoShot { Cls = HeroClass.Warrior, Skill = "Berserker Awakening", Ahead = 0f, Spread = 40f, Count = 3, Hold = 3.2f },
            new ChoreoShot { Cls = HeroClass.Assassin, Skill = "Shadow Strike", Ahead = 24f, Spread = 14f, Count = 4, Hold = 1.6f },
            new ChoreoShot { Cls = HeroClass.Assassin, Skill = "Shadow Step", Ahead = 76f, Spread = 4f, Count = 1, Hold = 1.8f },
            new ChoreoShot { Cls = HeroClass.Assassin, Skill = "Phantom Rush", Ahead = 48f, Spread = 14f, Count = 5, Hold = 2.2f },
            new ChoreoShot { Cls = HeroClass.Assassin, Skill = "Nightfall Execution", Ahead = 0f, Spread = 36f, Count = 6, Hold = 2.4f },
            new ChoreoShot { Cls = HeroClass.Cleric, Skill = "Spirit Blessing", Ahead = 0f, Spread = 40f, Count = 3, Hold = 2.4f },
            new ChoreoShot { Cls = HeroClass.Cleric, Skill = "Divine Aegis", Ahead = 0f, Spread = 40f, Count = 3, Hold = 2.4f },
            new ChoreoShot { Cls = HeroClass.Cleric, Skill = "Heal", Ahead = 0f, Spread = 40f, Count = 3, Hold = 1.6f },
            new ChoreoShot { Cls = HeroClass.Cleric, Skill = "Divine Light", Ahead = 48f, Spread = 20f, Count = 5, Hold = 1.8f },
            new ChoreoShot { Cls = HeroClass.Cleric, Skill = "Sanctuary", Ahead = 0f, Spread = 40f, Count = 3, Hold = 3.2f },
            new ChoreoShot { Cls = HeroClass.Cleric, Skill = "Guardian Spirit", Ahead = 0f, Spread = 40f, Count = 3, Hold = 2.4f },
            new ChoreoShot { Cls = HeroClass.Cleric, Skill = "Purification", Ahead = 0f, Spread = 34f, Count = 5, Hold = 1.8f },
            new ChoreoShot { Cls = HeroClass.Cleric, Skill = "Divine Ascension", Ahead = 0f, Spread = 50f, Count = 6, Hold = 2.6f },
            // Battlemage (Wizard class, 09/12/2026): --record-choreo cryo-punch,meteor-knuckle,frost-barrage,glacier-breaker,astral-guard,absolute-frost,thermal-overdrive,stellar-zero
            new ChoreoShot { Cls = HeroClass.Wizard, Skill = "Cryo Punch", Ahead = 56f, Spread = 10f, Count = 3, Hold = 1.4f },
            new ChoreoShot { Cls = HeroClass.Wizard, Skill = "Meteor Knuckle", Ahead = 60f, Spread = 14f, Count = 4, Hold = 1.6f },
            new ChoreoShot { Cls = HeroClass.Wizard, Skill = "Frost Barrage", Ahead = 60f, Spread = 22f, Count = 5, Hold = 3.4f },
            new ChoreoShot { Cls = HeroClass.Wizard, Skill = "Glacier Breaker", Ahead = 30f, Spread = 70f, Count = 4, Line = true, Hold = 1.6f },
            new ChoreoShot { Cls = HeroClass.Wizard, Skill = "Astral Guard", Ahead = 0f, Spread = 40f, Count = 3, Hold = 2.6f },
            new ChoreoShot { Cls = HeroClass.Wizard, Skill = "Absolute Frost", Ahead = 0f, Spread = 34f, Count = 6, Hold = 2.2f },
            new ChoreoShot { Cls = HeroClass.Wizard, Skill = "Thermal Overdrive", Ahead = 66f, Spread = 26f, Count = 5, Hold = 2.4f },
            new ChoreoShot { Cls = HeroClass.Wizard, Skill = "Stellar Zero", Ahead = 72f, Spread = 40f, Count = 7, Hold = 3.6f },
            new ChoreoShot { Cls = HeroClass.Mechanic, Skill = "Rocket Barrage", Ahead = 55f, Spread = 28f, Count = 6, Hold = 3.6f },
            new ChoreoShot { Cls = HeroClass.Mechanic, Skill = "Power Shot", Ahead = 50f, Spread = 50f, Count = 4, Line = true, Hold = 1.6f },
            new ChoreoShot { Cls = HeroClass.Mechanic, Skill = "Plasma Barrage", Ahead = 48f, Spread = 30f, Count = 6, Hold = 1.6f },
            new ChoreoShot { Cls = HeroClass.Mechanic, Skill = "Target Lock", Ahead = 0f, Spread = 60f, Count = 6, Hold = 1.6f },
            new ChoreoShot { Cls = HeroClass.Mechanic, Skill = "Rocket Punch", Ahead = 30f, Spread = 30f, Count = 3, Line = true, Hold = 1.6f },
            new ChoreoShot { Cls = HeroClass.Mechanic, Skill = "Deploy Turret", Ahead = 0f, Spread = 50f, Count = 4, Hold = 4.0f },
            new ChoreoShot { Cls = HeroClass.Mechanic, Skill = "EMP Burst", Ahead = 0f, Spread = 30f, Count = 6, Hold = 1.8f },
            new ChoreoShot { Cls = HeroClass.Mechanic, Skill = "Orbital Cannon", Ahead = 100f, Spread = 40f, Count = 6, Hold = 3.0f },
            // Archer light FX (2026-11-26): --record-choreo piercing-arrow,multi-shot,eagle-eye,arrow-rain,binding-shot,wind-step,hunter's-focus,starfall-volley
            new ChoreoShot { Cls = HeroClass.Archer, Skill = "Piercing Arrow", Ahead = 40f, Spread = 70f, Count = 4, Line = true, Hold = 1.4f },
            new ChoreoShot { Cls = HeroClass.Archer, Skill = "Multi Shot", Ahead = 64f, Spread = 30f, Count = 5, Hold = 1.4f },
            new ChoreoShot { Cls = HeroClass.Archer, Skill = "Eagle Eye", Ahead = 0f, Spread = 50f, Count = 2, Hold = 2.0f },
            new ChoreoShot { Cls = HeroClass.Archer, Skill = "Arrow Rain", Ahead = 96f, Spread = 34f, Count = 6, Hold = 2.0f },
            new ChoreoShot { Cls = HeroClass.Archer, Skill = "Binding Shot", Ahead = 60f, Spread = 4f, Count = 1, Hold = 1.8f },
            new ChoreoShot { Cls = HeroClass.Archer, Skill = "Wind Step", Ahead = 90f, Spread = 10f, Count = 2, Hold = 1.6f },
            new ChoreoShot { Cls = HeroClass.Archer, Skill = "Hunter's Focus", Ahead = 0f, Spread = 50f, Count = 2, Hold = 2.0f },
            new ChoreoShot { Cls = HeroClass.Archer, Skill = "Starfall Volley", Ahead = 112f, Spread = 46f, Count = 7, Hold = 2.8f },
        };

        /// <summary>
        /// --record-choreo [filter]: scripted comparison video. Earth Break (warrior), each wizard tree skill, then Rocket Barrage (mechanic) are cast at a monster group, one after the other.
        /// filter = comma list of skill names to keep (default all). 60 fps fixed step: frame_#####.png + audio.wav (AudioRenderer) to --shot-path.
        /// </summary>
        IEnumerator RecordChoreo(string filter)
        {
            Time.captureFramerate = 60;
            Directory.CreateDirectory(shotPath);
            Hud.CaptureClean = true;
            var audio = new List<float>(48000 * 2 * 40);
            int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2, frame = 0;
            AudioRenderer.Start();
            HeroClass? current = null;
            foreach (ChoreoShot s in ChoreoShots)
            {
                if (filter != "all" && !("," + filter.ToLowerInvariant() + ",").Contains("," + s.Skill.ToLowerInvariant().Replace(' ', '-') + ",")) continue;
                if (current != s.Cls) { session.Spawn(s.Cls); current = s.Cls; yield return null; }
                HeroController hero = GameSession.Hero;
                hero.God = true;
                foreach (Monster m in new List<Monster>(Monster.All)) Destroy(m.gameObject); // incl. the Frostfang King: it would walk into the shot
                HideCanvases();
                Vector2 spot = FindOpenSpot();
                hero.Teleport(spot, ChoreoFacing(faceArg));                               // --face down|up|right (10/12: Cryo Punch 4 directions), west by default
                Debug.Log("[ZenoniaProto] choreo spot " + spot + " for " + s.Skill);
                if (zoom > 0f) Camera.main.orthographicSize = zoom;
                ChoreoShot placed = s;
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--dummy-dist") >= 0) { placed.Ahead = dummyDist; placed.Line = true; placed.Spread = 32f; } // 10/12: same target distance in every --face (Cryo Punch speed check)
                PlaceGroup(hero, placed, ChoreoFacing(faceArg));
                yield return null;
                int castAt = frame + 24, endAt = castAt + Mathf.RoundToInt(s.Hold * 60f), breakAt = s.BreakAt > 0f ? castAt + Mathf.RoundToInt(s.BreakAt * 60f) : -1;
                for (; frame < endAt; frame++)
                {
                    if (frame == castAt - 12 && (s.Skill == "Heal" || s.Skill == "Sanctuary" || s.Skill == "Divine Ascension")) { hero.God = false; hero.TakeDamage(Mathf.RoundToInt(hero.MaxHp * 0.5f), true); hero.God = true; } // heals need a hurt ally (the caster)
                    if (frame == castAt) Debug.Log("[ZenoniaProto] choreo cast " + s.Skill + " => " + CastByName(hero, s.Skill));
                    if (frame == breakAt) { GameObject go = GameObject.Find("Choreo_mana-shield"); if (go != null) go.GetComponent<SkillChoreoPlayer>().End(true); }
                    yield return new WaitForEndOfFrame();
                    Save(Path.Combine(shotPath, "frame_" + frame.ToString("D5") + ".png"));
                    int n = AudioRenderer.GetSampleCountForCaptureFrame() * channels;
                    var buf = new NativeArray<float>(n, Allocator.Temp);
                    AudioRenderer.Render(buf);
                    for (int i = 0; i < n; i++) audio.Add(buf[i]);
                    buf.Dispose();
                }
            }
            AudioRenderer.Stop();
            WriteWav(Path.Combine(shotPath, "audio.wav"), audio, channels, AudioSettings.outputSampleRate);
            Debug.Log("[ZenoniaProto] recorded choreo " + frame + " frames");
            Application.Quit();
        }

        /// <summary>uGUI HUD / chat off so the frames show only the world.</summary>
        static void HideCanvases() { foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false; }

        /// <summary>Open snow west of the hero: free run of 150 units to the west, room north / south of it, nearest to the usual capture tile.</summary>
        static Vector2 FindOpenSpot()
        {
            Vector2 spot;
            if (TryOpenSpot(150f, out spot) || TryOpenSpot(90f, out spot)) return spot; // other maps (cave, forest) rarely have 150 free units: 90 still fits an area skill
            Debug.LogWarning("[ZenoniaProto] choreo: no open spot, using the default tile");
            return spot;
        }

        static bool TryOpenSpot(float run, out Vector2 spot)
        {
            Vector2 home = FrostHollowMap.TileFeet(11, 6, 2f), best = home;
            float bestD = float.MaxValue; bool found = false;
            for (int tx = 4; tx < GameConfig.TilesW - 4; tx++)
                for (int ty = 4; ty < GameConfig.TilesH - 4; ty++)
                {
                    Vector2 p = FrostHollowMap.TileFeet(tx, ty, 2f);
                    bool ok = true;
                    for (float d = -run; d <= 16f && ok; d += 10f)
                        for (float dy = -24f; dy <= 24f && ok; dy += 24f) ok = !FrostHollowMap.RectBlocked(p.x + d - 4f, p.y + dy, 8f, 6f);
                    float dist = (p - home).sqrMagnitude;
                    if (ok && dist < bestD) { bestD = dist; best = p; found = true; }
                }
            spot = best;
            return found;
        }

        /// <summary>Casts the tree skill with that display name at rank 3 (ignores MP / cooldown: the video is about the art).</summary>
        static bool CastByName(HeroController hero, string name)
        {
            foreach (SkillDef d in SkillTable.ForClass(hero.Rpg.ClassId)) if (d.Name == name) return SkillExecutor.Cast(hero, d.Index, 3);
            return false;
        }

        /// <summary>Hero facing of the choreography shots: --face down (0) / up (1) / right (3), else west (2).</summary>
        static int ChoreoFacing(string face) { return face == "down" ? 0 : face == "up" ? 1 : face == "right" ? 3 : 2; }

        /// <summary>Monsters ahead of the (west-facing unless --face) hero: a ring around the point `Ahead` units away, or a row along the aim line.</summary>
        static void PlaceGroup(HeroController hero, ChoreoShot s, int f = 2)
        {
            Transform root = GameObject.Find("ZenoniaProto").transform;
            Vector2 fwd = f == 0 ? new Vector2(0f, -1f) : f == 1 ? new Vector2(0f, 1f) : f == 3 ? new Vector2(1f, 0f) : new Vector2(-1f, 0f), centre = hero.Position + fwd * s.Ahead;
            for (int i = 0; i < s.Count; i++)
            {
                Vector2 p;
                if (s.Line) p = hero.Position + fwd * (s.Ahead + s.Spread * i / (s.Count - 1)) + new Vector2(0f, (i % 2) * 2f);
                else
                {
                    float a = i * Mathf.PI * 2f / s.Count + 0.4f;
                    p = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f) * s.Spread * (i % 2 == 0 ? 1f : 0.55f);
                }
                Monster.Create(root, i % 3 == 2 ? MonsterDef.IceGoblin : MonsterDef.FrostSlime, FreeSpotNear(hero.Position, p), -1);
            }
        }
    }
}
