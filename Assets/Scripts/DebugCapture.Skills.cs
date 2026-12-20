using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// --skill-ui "t=step;t=step": runs skill screen / magazine steps at t seconds after start (screenshots via --shots at the right moments).
    /// The screen is opened through UiScreens, so the steps drive whichever look is switched on: the old tree window (SkillTreeWindow) or,
    /// with --ui-new skill, the Training Hall (TrainingHallWindow). Learn / assign go through the real window handlers (Tap*), so the UI path is exercised.
    /// Steps: auto (toggle Auto-battle) | open | close | level:N | learn:I[:times] | select:I | assign (= assign-mode) | slot:K (flat magazine slot 0-8, 0 = Dash)
    ///        | respec (first = arm / ask, second = confirm) | confirm-respec (the Respec question only) | gold:N | mp (refill HP / MP)
    ///        | cast:I (hero.TryCastSkill) | face:D | page:D (touch magazine, window closed)
    ///        | aim:I:DX:DY (Ground skill preview at the hero + DX, DY tenths of a tile) | aim-confirm (cast it there).
    /// Training Hall only: tier:T (plank 0-2) | drag:I:K (statue I dropped on slot K) | move:K:J (slot K dropped on slot J) | unslot:K (slot K dropped off the belt)
    ///        | drag-demo:I:K (statue I held on its way to slot K).
    /// </summary>
    public partial class DebugCapture
    {
        string skillUi;

        IEnumerator RunSkillUi(float start)
        {
            foreach (string item in skillUi.Split(';'))
            {
                string[] ts = item.Split('=');
                float at = float.Parse(ts[0], CultureInfo.InvariantCulture);
                while (Time.realtimeSinceStartup - start < at) yield return null;
                if (ts[1].Trim()=="partybuffs" && !ReleaseBuild.IsRelease && NetMode.IsOffline)
                {
                    var caster=GameSession.Hero;
                    var origin=caster.Position;
                    var mage=session.SpawnPartyMember(HeroClass.Wizard, origin+new Vector2(51,19), 0);
                    var warrior=session.SpawnPartyMember(HeroClass.Warrior, origin+new Vector2(-48,17), 0);
                    var far=session.SpawnPartyMember(HeroClass.Assassin, origin+new Vector2(100,-22), 0);
                    yield return new WaitForSeconds(.52f);
                    SkillUiStep("bless");
                    yield return new WaitForSeconds(3.35f);
                    SkillUiStep("aegis");
                    yield return new WaitForSeconds(1.55f);
                    foreach(var h in new[]{caster,mage,warrior,far})
                        Debug.Log("[PartyBuff] distance="+Vector2.Distance(origin,h.Position)
                            +" ATK="+ClericBuffStatusSource.LeftMs(h,ClericBuffStatusSource.Atk)
                            +" DEF="+ClericBuffStatusSource.LeftMs(h,ClericBuffStatusSource.Def));
                    continue;
                }
                if (ts[1].Trim()=="buffpair")
                {
                    SkillUiStep("bless");
                    yield return new WaitForSeconds(3.35f);
                    SkillUiStep("aegis");
                    continue;
                }
                try { SkillUiStep(ts[1].Trim()); }
                catch (Exception e) { Debug.LogError("[ZenoniaProto] --skill-ui step '" + item + "' failed: " + e.Message); }
            }
        }

        static void SkillUiStep(string step)
        {
            string[] p = step.Split(':');
            HeroController hero = GameSession.Hero;
            PlayerState rpg = hero != null ? hero.Rpg : null;
            int a = p.Length > 1 ? int.Parse(p[1], CultureInfo.InvariantCulture) : 0, b = p.Length > 2 ? int.Parse(p[2], CultureInfo.InvariantCulture) : 1;
            bool hall = TrainingHallWindow.IsOpen; // the rebuilt look is showing: same steps, its handlers
            switch (p[0])
            {
                case "open": UiScreens.Open(UiScreen.Skill); break;
                case "close": UiScreens.Close(UiScreen.Skill); break;
                case "level": rpg.Level = a; rpg.RecomputeStats(); break;
                case "gold": rpg.Gold = a; break;
                case "mp": rpg.Mp = rpg.MaxMp; rpg.Hp = rpg.MaxHp; break;
                case "learn":
                    if (hall) { TrainingHallWindow.TapNode(a); for (int i = 0; i < b; i++) TrainingHallWindow.TapLearn(); }
                    else { SkillTreeWindow.TapNode(a); for (int i = 0; i < b; i++) SkillTreeWindow.TapLearn(); }
                    break;
                case "select": if (hall) TrainingHallWindow.TapNode(a); else SkillTreeWindow.TapNode(a); break;
                case "assign": case "assign-mode": if (hall) TrainingHallWindow.TapAssign(); else SkillTreeWindow.TapAssign(); break;
                case "slot": if (hall) TrainingHallWindow.TapSlot(a); else SkillTreeWindow.TapSlot(a); break;
                case "respec": case "confirm-respec": if (hall) TrainingHallWindow.TapRespec(); else SkillTreeWindow.TapRespec(); break;
                case "tier": TrainingHallWindow.TapTier(a); break;
                case "drag": TrainingHallWindow.TestDragStatue(a, b); break;
                case "move": TrainingHallWindow.TestDragSlot(a, b); break;
                case "unslot": TrainingHallWindow.TestDragSlot(a, -1); break;
                case "drag-demo": TrainingHallWindow.TestDragDemo(a, b); break;
                case "bless": case "aegis":
                    if (!ReleaseBuild.IsRelease && NetMode.IsOffline && hero.Class.Id == HeroClass.Cleric)
                    {
                        Vector2? target;
                        bool cast=SkillExecutor.Cast(hero,p[0]=="bless"?1:2,1,0,hero.Position,out target);
                        Debug.Log("[Cleric] "+p[0]+" cast="+cast);
                    }
                    break;
                case "forest": case "fullheal": case "hymn": case "bloom": case "tide": // Offline preview of the real Sanctuary zone, without touching saved skill ranks.
                    if (!ReleaseBuild.IsRelease && NetMode.IsOffline && hero.Class.Id == HeroClass.Cleric)
                    {
                        rpg.Hp = p[0] == "fullheal" || p[0] == "hymn" ? rpg.MaxHp : Mathf.Max(1,rpg.MaxHp*.25f);
                        Vector2? point;
                        bool ok;
                        ClericSanctuaryLightFx.PreviewHymn = p[0] == "hymn";
                        ClericSanctuaryLightFx.PreviewBloom = p[0] == "bloom";
                        ClericSanctuaryLightFx.PreviewTide = p[0] == "tide";
                        try { ok=SkillExecutor.Cast(hero,p[0] == "fullheal" ? 0 : 4,1,0,hero.Position,out point); }
                        finally { ClericSanctuaryLightFx.PreviewHymn = ClericSanctuaryLightFx.PreviewTide = ClericSanctuaryLightFx.PreviewBloom = false; }
                        Debug.Log("["+p[0]+"] cast="+ok+" center="+point+" HP="+hero.Hp+"/"+hero.MaxHp);
                    }
                    break;
                case "cast": Debug.Log("[ZenoniaProto] cast " + a + " => " + hero.TryCastSkill(a)); break;
                case "aim": // aim:I:DX:DY (tenths of a tile from the hero): the Ground skill preview as the mouse would leave it (GroundAimInput)
                    float dx = p.Length > 2 ? float.Parse(p[2], CultureInfo.InvariantCulture) / 10f : 3f, dy = p.Length > 3 ? float.Parse(p[3], CultureInfo.InvariantCulture) / 10f : 0f;
                    Debug.Log("[ZenoniaProto] aim " + a + " => " + GroundAimInput.TestAim(a, hero.Position + new Vector2(dx, dy) * GameConfig.TileUnits));
                    break;
                case "aim-confirm": GroundAimInput.TestConfirm(); break;
                case "face": hero.Teleport(hero.Position, a); break;
                case "auto": AutoBattle.Toggle(hero); break;
                case "page": TouchControls.CycleMagazine(a); break;
                default: Debug.LogError("[ZenoniaProto] unknown --skill-ui step " + step); break;
            }
            Debug.Log("[ZenoniaProto] skill-ui " + step + " -> sp " + (rpg != null ? rpg.SkillPointsFree : -1) + " ranks " + (rpg != null ? string.Join(",", rpg.Skills.ToList()) : ""));
        }
    }
}
