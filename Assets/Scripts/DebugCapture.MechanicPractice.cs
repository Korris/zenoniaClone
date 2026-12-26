using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    public partial class HeroController
    {
        internal bool PracticeBot;
        internal void PracticeReset(Vector2 point)
        {
            ResetSkillState();
            combo.Reset();
            Teleport(point,3);
            hp = MaxHp;
            rpg.Mp = rpg.MaxMp;
            WingsDef w = WingsCatalog.ForClass(rpg.ClassId, 3); // sparring: both sides wear their class's tier-3 wings (user 26/12/2026)
            if (w != null) view.SetWings(w.Id);
        }
    }

    public partial class DebugCapture
    {
        IEnumerator MechanicPractice(GameSession game, HeroController player)
        {
            var p = player.Rpg;
            bool unlock = SkillRanks.DevUnlockAll;
            int bonus = SkillRanks.DevBonus;
            try
            {
                SkillRanks.DevUnlockAll = true;
                SkillRanks.DevBonus = 100;
                for (int pass=0;pass<5;pass++)
                    for (int i=0;i<8;i++) if (p.Skills[i]<5) p.LearnSkill(i);
                for (int i=0;i<8;i++) p.Loadout.Assign(i,i,p.Skills);
            }
            finally { SkillRanks.DevUnlockAll=unlock; SkillRanks.DevBonus=bonus; }
            foreach (Monster mob in new List<Monster>(Monster.All)) Destroy(mob.gameObject);
            yield return null;
            Vector2 center = FrostHollowMap.TileFeet(41,39,2f);
            HeroController bot = game.CreateProxyHero(HeroClassDef.Get(HeroClass.Mechanic),62001,false);
            bot.Retire(); // only its targetable opponent body participates in combat
            bot.PracticeBot=true;
            bot.Rpg.Level=player.Rpg.Level; // same level as the player (user 26/12/2026: "cho con bot cùng level và mang cánh 3 như tui")
            bot.Rpg.RecomputeStats();
            WingsDef botWings = WingsCatalog.ForClass(bot.Rpg.ClassId, 3);
            if (botWings != null) bot.View.SetWings(botWings.Id);
            var stats = new MonsterDef("Mechanic",MonsterDef.FrostSlime.Sheet,
                Mathf.Max(900f,player.AtkStat*25f),bot.Rpg.Atk,bot.Rpg.Def,42f,9,
                hitW:15f,hitH:22f,bodyHeightPx:240f);
            while (player && bot && player==GameSession.Hero)
            {
                player.PracticeReset(center-Vector2.right*35f);
                Monster target = Monster.Create(bot.transform.parent,stats,center+Vector2.right*35f,-1);
                target.PracticeStart(bot);
                Debug.Log("[Practice] Ready (old duel): you Lv "+player.Rpg.Level+", bot Lv "+bot.Rpg.Level+" Mechanic, skills "+string.Join(",",p.Skills.ToList())+", HP "+target.Hp);
                while (player && bot && target && !target.IsDying && !player.IsDead)
                {
                    WingsDef pw = WingsCatalog.ForClass(p.ClassId, 3);
                    if (pw != null) player.View.SetWings(pw.Id);
                    p.Mp = Mathf.Min(p.MaxMp,p.Mp+GameClock.Dt*18f);
                    target.PracticeShow();
                    yield return null;
                }
                if (!bot || !player) yield break;
                ComboProjectile.RetireFor(bot);
                bool won=!player.IsDead;
                if (target) Destroy(target.gameObject);
                bot.ProxyApply(bot.Position,2,won ? HeroFlags.Dead : 0,won ? HeroPose.Death : HeroPose.Idle,0,0,won ? (byte)0 : (byte)255);
                yield return new WaitForSeconds(3.5f);
                while (player && player.IsDead) yield return null;
            }
        }
    }

    public partial class Monster
    {
        HeroController practiceOpponent;
        float practiceTime, practiceWait=.5f, practiceCast, practiceBlast;
        int practiceStep, practiceFacing=2;
        bool practiceFired, practiceMoving;
        Vector2 practiceAim;

        internal void PracticeStart(HeroController bot)
        {
            practiceOpponent=bot;
            body.forceRenderingOff=shadow.forceRenderingOff=true;
            PracticeShow();
        }

        internal void PracticeShow()
        {
            bool casting=practiceCast>0;
            var pose=casting ? HeroPose.Attack : flash>0 || IsAirborne ? HeroPose.Hurt :
                practiceMoving ? HeroPose.Walk : HeroPose.Idle;
            int flags=pose==HeroPose.Walk ? HeroFlags.Moving : 0;
            practiceOpponent.ProxyApply(Feet,practiceFacing,flags,pose,casting ? practiceStep : 0,
                casting ? 1-practiceCast/.55f : 0,(byte)Mathf.Clamp(255f*hp/MaxHp,1f,255f));
        }

        void PracticeMove(float dt)
        {
            var hero=GameSession.Hero;
            practiceMoving=false;
            if (!hero || hero.IsDead || hp>=MaxHp || dt<=0) return;
            practiceTime+=dt;
            Vector2 offset=hero.Position-Feet;
            float distance=offset.magnitude;
            if (practiceBlast>0 && (practiceBlast-=dt)<=0 && Vector2.Distance(hero.Position,practiceAim)<28f)
                hero.TakeDamage(Mathf.CeilToInt(hero.MaxHp*.16f));
            if (practiceCast>0)
            {
                practiceCast-=dt;
                if (!practiceFired && practiceCast<=.32f)
                {
                    practiceFired=true;
                    var bot=practiceOpponent;
                    if (practiceStep==4)
                    {
                        practiceAim=hero.Position;
                        bot.PlaySkillFx(7,2,Time.frameCount,practiceAim);
                        practiceBlast=.6f;
                        ShockRing.Spawn(practiceAim,28f,.6f,Color.red,UltimateFx.GroundFxOrder+6,1f,.9f);
                    }
                    else
                    {
                        Vector2 from=Feet+Vector2.up*7;
                        Vector2 aim=practiceAim+Vector2.up*7-from;
                        bot.PlayBoltFx(practiceStep,from,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg,false,0);
                    }
                }
                return;
            }
            practiceFacing= Mathf.Abs(offset.y)>Mathf.Abs(offset.x) ? (offset.y>0 ? 1 : 0) : (offset.x>0 ? 3 : 2);
            practiceWait-=dt;
            if (practiceWait<=0 && distance<88)
            {
                practiceStep=practiceStep%4+1;
                practiceCast=.55f;
                practiceWait=practiceStep==4 ? 1.45f : .74f;
                practiceFired=false;
                practiceAim=hero.Position;
                return;
            }
            Vector2 dir=offset.normalized;
            Vector2 move=dir*(distance>64 ? 1.25f : distance<35 ? -.74f : 0)
                + new Vector2(-dir.y,dir.x)*(.48f*Mathf.Sin(practiceTime*1.8f));
            bool bx,by;
            Vector2 next=FrostHollowMap.Move(Feet,move.x*dt*def.Speed,move.y*dt*def.Speed,def.HitW,def.HitH,out bx,out by);
            practiceMoving=(next-Feet).sqrMagnitude>.0001f;
            x=next.x; y=next.y;
        }
    }
}
