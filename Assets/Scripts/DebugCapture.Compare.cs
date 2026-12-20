using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// --record-compare attack|skills --shot-path DIR: the same fixed scene for comparing Warrior art between two builds, wearing the starter weapon and shield at +15.
    /// --class picks the hero (default Warrior). preview = the hero select's clip; dash = a dash left, right, down, up; attack = the combo facing left, right, down; skills = Earth Break, then Inferno Crash, facing left. 60 fps fixed step: frame_#####.png + audio.wav.
    /// </summary>
    public partial class DebugCapture
    {
        public const int CompareAttackSegment = 216, CompareAttackHold = 170;
        string compareArg;

        static string PreviewSkill(HeroClass id)
        {
            switch (id)
            {
                case HeroClass.Warrior: return "Earth Break";
                case HeroClass.Wizard: return "Astral Cataclysm";
                case HeroClass.Mechanic: return "Rocket Barrage";
                case HeroClass.Assassin: return "Phantom Rush";
                default: return "Divine Aegis";
            }
        }

        IEnumerator RecordCompare(string what)
        {
            if (what == "melee-spacing")
            {
                Time.captureFramerate = 60;
                Directory.CreateDirectory(shotPath);
                Hud.CaptureClean = true;
                session.Spawn(HeroClass.Warrior);
                yield return null;
                HideCanvases();
                foreach (Monster mob in new List<Monster>(Monster.All)) Destroy(mob.gameObject);
                var player = GameSession.Hero;
                player.God = true;
                player.Teleport(FrostHollowMap.TileFeet(37,39,2f),3);
                Camera.main.orthographicSize = 65f;
                for (int i=0;i<80;i++) yield return null;
                var defs = new[] { MonsterDef.SunHermitBouncer, MonsterDef.FrostSlime,
                    MonsterDef.SunCoralHopper, MonsterDef.SunCoconutBruiser };
                var offsets = new[] { new Vector2(47,0), new Vector2(12,2),
                    new Vector2(-40,8), new Vector2(-35,-22) };
                var group = new List<Monster>();
                var parent = GameObject.Find("ZenoniaProto").transform;
                for (int i=0;i<Mathf.Clamp(dummies,1,4);i++)
                    group.Add(Monster.Create(parent,defs[i],player.Position+offsets[i],-1));
                for (int n=0;n<480;n++)
                {
                    yield return new WaitForEndOfFrame();
                    if (n%12==0) foreach (var mob in group)
                        Debug.Log($"[Spacing] {n} {group.IndexOf(mob)} {mob.NetStateCode} {Vector2.Distance(mob.Feet,player.Position):F2}");
                    if (n%3==0) Save(Path.Combine(shotPath,$"approach_{n/3:D3}.png"));
                }
                Application.Quit();
                yield break;
            }
            if (what == "lion-ten")
            {
                Time.captureFramerate = 60;
                Directory.CreateDirectory(shotPath);
                Hud.CaptureClean = true;
                session.Spawn(HeroClass.Warrior);
                yield return null;
                HideCanvases();
                foreach (Monster mob in new List<Monster>(Monster.All)) Destroy(mob.gameObject);
                var player = GameSession.Hero;
                player.God = true;
                player.Teleport(FrostHollowMap.TileFeet(41,39,2f),3);
                Camera.main.orthographicSize = 39f;
                for (int i=0;i<10;i++)
                {
                    player.View.SetGear(i,false);
                    for (int n=0;n<(i==0 ? 110 : 5);n++) yield return null;
                    yield return new WaitForEndOfFrame();
                    Save(Path.Combine(shotPath,"tier"+i+".png"));
                    Debug.Log("[Lion] "+i+" -> "+player.View.AnimalBladeTier);
                }
                Application.Quit();
                yield break;
            }
            Time.captureFramerate = 60;
            Directory.CreateDirectory(shotPath);
            Hud.CaptureClean = true;
            session.Spawn(classArg != null ? ParseClass(classArg) : HeroClass.Warrior);
            yield return null;
            HeroController hero = GameSession.Hero;
            hero.God = true;
            PlayerState p = hero.Rpg;
            if (what != "preview" && what != "combo4") foreach (string slot in new[] { Slots.Weapon, Slots.Offhand }) { Item it = p.GetEquipped(slot); if (it != null) it.enhance = 15; }
            p.RecomputeStats();
            RpgSession.SyncGear();
            Debug.Log("[ZenoniaProto] compare gear: tier " + ItemInfo.ArtTier(p.GetEquipped(Slots.Weapon)) + " +" + p.GetEquipped(Slots.Weapon).enhance);
            HideCanvases();
            Vector2 spot = FindOpenSpot();
            var audio = new List<float>(48000 * 2 * 30);
            int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2, frame = 0;
            AudioRenderer.Start();
            System.Action capture = () =>
            {
                Save(Path.Combine(shotPath, "frame_" + frame.ToString("D5") + ".png"));
                int n = AudioRenderer.GetSampleCountForCaptureFrame() * channels;
                var buf = new NativeArray<float>(n, Allocator.Temp);
                AudioRenderer.Render(buf);
                for (int i = 0; i < n; i++) audio.Add(buf[i]);
                buf.Dispose();
            };
            if (what == "inferno")
            {
                foreach (Monster m in new List<Monster>(Monster.All)) Destroy(m.gameObject);
                hero.Teleport(FrostHollowMap.TileFeet(37,39,2f),3);
                Camera.main.orthographicSize = zoom > 0f ? zoom : 76f;
                hero.View.SetGear(9,false);
                for (int i=0;i<80;i++) yield return null;
                for (;frame<228;frame++)
                {
                    if (frame==36) Debug.Log("[InfernoPreview] "+CastByName(hero,"Inferno Crash"));
                    yield return new WaitForEndOfFrame();
                    capture();
                }
            }
            else if (what == "preview")
            {
                // The clip behind the hero select's preview window: the combo at a group of monsters, then the class's showpiece skill. Tools/record-hero-previews.ps1.
                LootDrop.NoDrops = true;
                Camera.main.orthographicSize = zoom > 0f ? zoom : 46f; // the group stands ahead of the hero (left); the clip crops the right edge
                string skill = PreviewSkill(hero.Class.Id);
                ChoreoShot shot = default(ChoreoShot);
                foreach (ChoreoShot c in ChoreoShots) if (c.Skill == skill) shot = c;
                foreach (Monster m in new List<Monster>(Monster.All)) Destroy(m.gameObject);
                hero.Teleport(spot, 2);
                PlaceGroup(hero, shot);
                yield return null;
                int castAt = 130, endAt = castAt + Mathf.RoundToInt(Mathf.Min(shot.Hold, 3.4f) * 60f), local = 0;
                InputAdapter.BotPressed = k => k == GameKey.Attack && local >= 15 && local < castAt - 25;
                for (; local < endAt; local++, frame++)
                {
                    if (local == castAt) Debug.Log("[ZenoniaProto] preview cast " + skill + " => " + CastByName(hero, skill));
                    yield return new WaitForEndOfFrame();
                    capture();
                }
                InputAdapter.BotPressed = null;
            }
            else if (what == "dash")
            {
                Camera.main.orthographicSize = zoom > 0f ? zoom : 42f;
                foreach (GameKey key in new[] { GameKey.Left, GameKey.Right, GameKey.Down, GameKey.Up })
                {
                    hero.Teleport(spot + new Vector2(key == GameKey.Left ? 30f : key == GameKey.Right ? -30f : 0f, key == GameKey.Up ? -30f : key == GameKey.Down ? 30f : 0f), 0);
                    int local = 0;
                    InputAdapter.BotHeld = k => k == key && local >= 16 && local < 40;
                    InputAdapter.BotPressed = k => k == GameKey.Dash && local == 18;
                    for (; local < 70; local++, frame++)
                    {
                        if (local % 20 == 0) foreach (Monster m in new List<Monster>(Monster.All)) Destroy(m.gameObject);
                        yield return new WaitForEndOfFrame();
                        capture();
                    }
                }
                InputAdapter.BotHeld = null;
                InputAdapter.BotPressed = null;
            }
            else if (what == "combo4")
            {
                // Idle, then the whole combo, in all four directions.
                Camera.main.orthographicSize = zoom > 0f ? zoom : 42f;
                foreach (int dir in new[] { 0, 1, 2, 3 })
                {
                    hero.Teleport(spot, dir);
                    int local = 0;
                    InputAdapter.BotPressed = k => k == GameKey.Attack && local >= 40 && local < 110;
                    for (; local < 170; local++, frame++)
                    {
                        if (local % 20 == 0) foreach (Monster m in new List<Monster>(Monster.All)) Destroy(m.gameObject);
                        yield return new WaitForEndOfFrame();
                        capture();
                    }
                }
                InputAdapter.BotPressed = null;
                // attack3 is also the cast pose: one skill facing the camera.
                hero.Teleport(spot, 0);
                for (int local = 0; local < 220; local++, frame++)
                {
                    if (local == 20) Debug.Log("[ZenoniaProto] compare cast => " + CastByName(hero, PreviewSkill(hero.Class.Id)));
                    yield return new WaitForEndOfFrame();
                    capture();
                }
                foreach (GameKey key in new[] { GameKey.Left, GameKey.Right, GameKey.Down, GameKey.Up })
                {
                    hero.Teleport(spot, 0);
                    int local = 0;
                    InputAdapter.BotHeld = k => k == key;
                    for (; local < 40; local++, frame++)
                    {
                        yield return new WaitForEndOfFrame();
                        capture();
                    }
                }
                InputAdapter.BotHeld = null;
            }
            else if (what == "attack")
            {
                Camera.main.orthographicSize = zoom > 0f ? zoom : 42f;
                foreach (int dir in new[] { 2, 3, 0 })
                {
                    hero.Teleport(spot, dir);
                    int local = 0;
                    InputAdapter.BotPressed = k => k == GameKey.Attack && local >= 20 && local < CompareAttackHold;
                    for (; local < CompareAttackSegment; local++, frame++)
                    {
                        if (local % 20 == 0) foreach (Monster m in new List<Monster>(Monster.All)) Destroy(m.gameObject); // nothing in the shot, and nothing to turn towards
                        yield return new WaitForEndOfFrame();
                        capture();
                    }
                }
                InputAdapter.BotPressed = null;
            }
            else
            {
                Camera.main.orthographicSize = zoom > 0f ? zoom : 62f;
                foreach (string skill in new[] { "Earth Break", "Inferno Crash" })
                {
                    foreach (Monster m in new List<Monster>(Monster.All)) Destroy(m.gameObject);
                    hero.Teleport(spot, 2);
                    foreach (ChoreoShot s in ChoreoShots) if (s.Skill == skill) PlaceGroup(hero, s);
                    yield return null;
                    for (int local = 0; local < 300; local++, frame++)
                    {
                        if (local == 30) Debug.Log("[ZenoniaProto] compare cast " + skill + " => " + CastByName(hero, skill));
                        yield return new WaitForEndOfFrame();
                        capture();
                    }
                }
            }
            AudioRenderer.Stop();
            WriteWav(Path.Combine(shotPath, "audio.wav"), audio, channels, AudioSettings.outputSampleRate);
            Debug.Log("[ZenoniaProto] recorded compare " + frame + " frames");
            Application.Quit();
        }
    }
}
