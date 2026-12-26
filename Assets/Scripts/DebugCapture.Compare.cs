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
            if (what=="deer")
            {
                foreach (Monster m in new List<Monster>(Monster.All)) Destroy(m.gameObject);
                hero.Teleport(FrostHollowMap.TileFeet(37,39,2f),0);
                Camera.main.orthographicSize=48;
                for(int j=0;j<1080;j++)
                {
                    yield return new WaitForEndOfFrame();
                    if(j%2!=0 || j<222 || (j>=504 && j<810)) continue;
                    capture(); frame++;
                }
                foreach(GameKey key in new[]{GameKey.Right,GameKey.Up,GameKey.Left,GameKey.Down})
                {
                    int tick=0;
                    InputAdapter.BotHeld=k=>k==key && tick<58;
                    InputAdapter.BotPressed=k=>k==GameKey.Attack && tick>=62 && tick<92;
                    for(;tick<132;tick++)
                    {
                        yield return new WaitForEndOfFrame();
                        if(tick%2==0){capture();frame++;}
                    }
                }
                InputAdapter.BotHeld=null;
                InputAdapter.BotPressed=null;
            }
            else if (what=="rabbit-idle")
            {
                hero.Teleport(FrostHollowMap.TileFeet(37,39,2f),0);
                Camera.main.orthographicSize=43;
                for (int j=0;j<1080;j++)
                {
                    yield return new WaitForEndOfFrame();
                    if (j%2!=0 || j<222 || (j>=504 && j<810)) continue;
                    capture();
                    frame++;
                }
            }
            else if (what=="fortune")
            {
                LootDrop.NoDrops=true;
                var parent=GameObject.Find("ZenoniaProto").transform;
                hero.Teleport(FrostHollowMap.TileFeet(37,39,2f),3);
                Camera.main.orthographicSize=86;
                for(int i=0;i<60;i++) yield return null;
                foreach(int roll in new[]{40,99})
                {
                    foreach(Monster m in new List<Monster>(Monster.All)) Destroy(m.gameObject);
                    yield return null;
                    Vector2 focus=hero.Position+new Vector2(105,2);
                    var group=new List<Monster>();
                    foreach(var offset in new[]{new Vector2(-12,-16),new Vector2(8,20),new Vector2(15,-4)})
                        group.Add(Monster.Create(parent,MonsterDef.FrostSlime,focus+offset-Vector2.up*6,-1));
                    for(int j=0;j<240;j++,frame++)
                    {
                        if(j==18) Debug.Log("[FortuneTest] roll "+roll+" "+SkillExecutor.Cast(hero,8,1,roll,focus,out _));
                        yield return new WaitForEndOfFrame();
                        if(j==126 || j==134) foreach(var m in group) if(m) Debug.Log($"[FortuneTest] {j} damage {m.MaxHp-m.Hp}");
                        capture();
                    }
                }
                bool oldCd=SkillCooldowns.DevNone, oldMp=SkillCooldowns.DevFreeMp;
                try
                {
                    SkillCooldowns.DevNone=SkillCooldowns.DevFreeMp=false;
                    float before=hero.Mp;
                    bool cast=hero.TryCastSkill(8);
                    Debug.Log($"[FortuneTest] bonus cast {cast} cd {hero.SkillCdLeftMs(8)} mp {before-hero.Mp}");
                }
                finally { SkillCooldowns.DevNone=oldCd; SkillCooldowns.DevFreeMp=oldMp; }
            }
            else if (what=="astral-press")
            {
                foreach(Monster mob in new List<Monster>(Monster.All)) Destroy(mob.gameObject);
                LootDrop.NoDrops=true;
                var parent=GameObject.Find("ZenoniaProto").transform;
                hero.Teleport(FrostHollowMap.TileFeet(37,39,2f),3);
                Camera.main.orthographicSize=108;
                for(int i=0;i<65;i++) yield return null;
                var focus=hero.Position+new Vector2(76,-26);
                var group=new List<Monster>();
                foreach(var offset in new[]{new Vector2(-39,5),new Vector2(-22,-23),new Vector2(21,-29),new Vector2(46,-5),new Vector2(34,24),new Vector2(72,22)})
                    group.Add(Monster.Create(parent,MonsterDef.FrostSlime,focus+offset-Vector2.up*6,-1));
                for(;frame<228;frame++)
                {
                    if(frame==24) Debug.Log("[PressTest] "+SkillExecutor.Cast(hero,7,1,0,focus,out _));
                    yield return new WaitForEndOfFrame();
                    if(frame==106 || frame==113 || frame==205)
                        foreach(var m in group) if(m) Debug.Log($"[PressTest] {frame} damage {m.MaxHp-m.Hp} air {m.IsAirborne}");
                    capture();
                }
            }
            else if (what=="arc-coil")
            {
                foreach(Monster mob in new List<Monster>(Monster.All)) Destroy(mob.gameObject);
                LootDrop.NoDrops=true;
                var parent=GameObject.Find("ZenoniaProto").transform;
                hero.Teleport(FrostHollowMap.TileFeet(37,39,2f),3);
                Camera.main.orthographicSize=59;
                for(int i=0;i<65;i++) yield return null;
                var group=new List<Monster>();
                foreach(var offset in new[]{new Vector2(41,10),new Vector2(65,37),new Vector2(69,-23)})
                    group.Add(Monster.Create(parent,MonsterDef.FrostSlime,hero.Position+offset-Vector2.up*6,-1));
                for(;frame<156;frame++)
                {
                    if(frame==24) Debug.Log("[ArcTest] "+SkillExecutor.Cast(hero,1,1));
                    yield return new WaitForEndOfFrame();
                    if(frame==47 || frame==55 || frame==65 || frame==110)
                        foreach(var m in group) if(m) Debug.Log($"[ArcTest] {frame} damage {m.MaxHp-m.Hp} stun {m.ArcStunned}");
                    capture();
                }
            }
            else if (what=="magnet-vortex")
            {
                foreach(Monster mob in new List<Monster>(Monster.All)) Destroy(mob.gameObject);
                LootDrop.NoDrops=true;
                var parent=GameObject.Find("ZenoniaProto").transform;
                hero.Teleport(FrostHollowMap.TileFeet(37,39,2f),3);
                Camera.main.orthographicSize=68;
                for(int i=0;i<65;i++) yield return null;
                Vector2 focus=hero.Position+Vector2.right*57;
                var group=new List<Monster>();
                foreach(var offset in new[]{new Vector2(-35,-16),new Vector2(12,29),new Vector2(34,-22)})
                    group.Add(Monster.Create(parent,MonsterDef.FrostSlime,focus+offset-Vector2.up*6,-1));
                var previous=new Vector2[group.Count];
                var angles=new float[group.Count];
                for(;frame<216;frame++)
                {
                    if(frame==24) Debug.Log("[MagnetTest] "+SkillExecutor.Cast(hero,3,1,0,focus,out _));
                    yield return new WaitForEndOfFrame();
                    for(int i=0;i<group.Count && frame<=140;i++)
                    {
                        if(!group[i]) continue;
                        Vector2 offset=group[i].Center-focus;
                        if(frame>51) angles[i]+=Vector2.SignedAngle(previous[i],offset);
                        previous[i]=offset;
                        if(frame==95 || frame==140) Debug.Log($"[MagnetTest] {frame} mob {i} turns {angles[i]/360f:F2} radius {offset.magnitude:F1}");
                    }
                    if(frame==25 || frame==130 || frame==161)
                        foreach(var m in group) if(m) Debug.Log("[MagnetTest] "+frame+" radius "+Vector2.Distance(m.Center,focus)+" damage "+(m.MaxHp-m.Hp));
                    capture();
                }
            }
            else if (what == "rocket-dash")
            {
                foreach(Monster mob in new List<Monster>(Monster.All)) Destroy(mob.gameObject);
                LootDrop.NoDrops=true;
                var parent=GameObject.Find("ZenoniaProto").transform;
                Camera.main.orthographicSize=54;
                for(int n=0;n<2;n++)
                {
                    Vector2 start=FrostHollowMap.TileFeet(n==0?37:41,39,2f);
                    hero.Teleport(start,n==0?3:2);
                    for(int j=0;j<65;j++) yield return null;
                    Monster target=n==0?null:Monster.Create(parent,MonsterDef.FrostSlime,start+new Vector2(-73,-7),-1);
                    for(int j=0;j<120;j++,frame++)
                    {
                        if(j==20) Debug.Log("[RocketTest] cast "+CastByName(hero,"Rocket Dash"));
                        yield return new WaitForEndOfFrame();
                        if(j==68) Debug.Log("[RocketTest] delta "+(hero.Position-start)+" damage "+(target ? target.MaxHp-target.Hp : 0));
                        capture();
                    }
                }
            }
            else if (what == "clockwork")
            {
                LootDrop.NoDrops = true;
                var parent=GameObject.Find("ZenoniaProto").transform;
                int[] lengths={132,210,120,420,336,204};
                int part=0;
                foreach(int slot in new[]{1,3,4,5,2,7})
                {
                    foreach(Monster mob in new List<Monster>(Monster.All)) Destroy(mob.gameObject);
                    hero.Teleport(FrostHollowMap.TileFeet(37,39,2f),3);
                    Camera.main.orthographicSize=slot==7?117:slot==4?80:68;
                    for(int i=0;i<35;i++) yield return null;
                    Vector2 goal=hero.Position+new Vector2(slot==5?32:54,slot==7?-18:0);
                    if(slot!=2)
                        foreach(var delta in new[]{new Vector2(-12,-4),new Vector2(15,21),new Vector2(15,-24)})
                            Monster.Create(parent,MonsterDef.FrostSlime,goal+delta+(slot==5?Vector2.right*35:Vector2.zero),-1);
                    for(int j=0;j<lengths[part];j++,frame++)
                    {
                        if(j==18) Debug.Log("[Clockwork] "+slot+" "+SkillExecutor.Cast(hero,slot,1,0,goal,out _));
                        yield return new WaitForEndOfFrame();
                        capture();
                    }
                    part++;
                }
                foreach(Monster mob in new List<Monster>(Monster.All)) Destroy(mob.gameObject);
                hero.Teleport(FrostHollowMap.TileFeet(37,39,2f),3);
                Camera.main.orthographicSize=58;
                for(int i=0;i<35;i++) yield return null;
                var dummy=Monster.Create(parent,MonsterDef.FrostSlime,hero.Position+Vector2.right*21,-1);
                int swingFrame=0;
                InputAdapter.BotPressed = k => k==GameKey.Attack && swingFrame>=15 && swingFrame<152;
                for(;swingFrame<186;swingFrame++,frame++)
                {
                    yield return new WaitForEndOfFrame();
                    capture();
                }
                Debug.Log("[Clockwork] basic damage "+(dummy ? dummy.MaxHp-dummy.Hp : -1));
                InputAdapter.BotPressed=null;
            }
            else if (what == "gear-mine")
            {
                foreach (Monster m in new List<Monster>(Monster.All)) Destroy(m.gameObject);
                hero.Teleport(FrostHollowMap.TileFeet(37,39,2f),3);
                Camera.main.orthographicSize = zoom > 0f ? zoom : 78f;
                for (int i=0;i<80;i++) yield return null;
                var parent = GameObject.Find("ZenoniaProto").transform;
                LootDrop.NoDrops = true;
                for (;frame<260;frame++)
                {
                    if (frame==24) Debug.Log("[MinePreview] "+CastByName(hero,"Triple Gear Mine"));
                    if (frame==108)
                        for(int i=0;i<3;i++)
                            Monster.Create(parent,MonsterDef.FrostSlime,TripleGearMine.Spot(hero.Position,Vector2.right,i)+Vector2.down*4,-1);
                    yield return new WaitForEndOfFrame();
                    capture();
                }
            }
            else if (what == "gearbreaker")
            {
                foreach (Monster m in new List<Monster>(Monster.All)) Destroy(m.gameObject);
                hero.Teleport(FrostHollowMap.TileFeet(37,39,2f),3);
                Camera.main.orthographicSize = zoom > 0f ? zoom : 76f;
                for (int i=0;i<80;i++) yield return null;
                var parent = GameObject.Find("ZenoniaProto").transform;
                LootDrop.NoDrops = true;
                foreach (Vector2 offset in new[] { new Vector2(31,14), new Vector2(-30,-18), new Vector2(27,-23) })
                    Monster.Create(parent,MonsterDef.FrostSlime,hero.Position+offset,-1);
                for (;frame<156;frame++)
                {
                    if (frame==24) Debug.Log("[GearbreakerPreview] "+CastByName(hero,"Gearbreaker"));
                    yield return new WaitForEndOfFrame();
                    capture();
                }
            }
            else if (what == "inferno")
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
