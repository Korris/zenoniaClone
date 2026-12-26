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
        internal int PracticeComboStep; // combo step of the bot's last swing / bolt (its damage multiplier)

        /// <summary>Sparring: a bot skill strike lands on every hit like on a monster; the 0.5 s hurt invuln (kept for monster hits) swallowed
        /// most of a multi-hit skill (Inferno Crash 13 hits in 0.45 s → 1) (26/12/2026 user: bot "dam len nguoi ko dc nhieu nhu len quai").</summary>
        internal void TakePracticeHit(int dmg) { invuln = 0f; float before = hp; TakeDamage(dmg); PracticeTaken += Mathf.RoundToInt(before - hp); }
        internal static int PracticeTaken; // HP the player lost to the bot this round (round log)

        /// <summary>Damage of the bot's combo step on `target`: ATK x the step's multiplier vs the target's DEF, crit like a player hit
        /// (was a flat 6.7 % of the player's MaxHp).</summary>
        internal int PracticeComboDamage(HeroController target)
        {
            int s = Mathf.Clamp(PracticeComboStep, 1, cls.Hits.Length);
            bool crit = Random.value < SkillDamageCtx.BaseCritChance + CritBonus;
            return CombatMath.Damage(AtkStat, cls.Hits[s - 1].Mult * (crit ? 1.6f : 1f), target.DefStat);
        }
        internal void PracticeReset(Vector2 point)
        {
            ResetSkillState();
            combo.Reset();
            Teleport(point,3);
            hp = MaxHp;
            rpg.Mp = rpg.MaxMp;
        }
    }

    public partial class DebugCapture
    {
        /// <summary>Offline sparring (--bot mechanic-duel / battlemage-duel): the player against a bot hero of `botClass` (26/12/2026 user: "cho mechanic va battlemage pk voi nhau thu").</summary>
        IEnumerator MechanicPractice(GameSession game, HeroController player, HeroClass botClass = HeroClass.Mechanic)
        {
            string botName = botClass == HeroClass.Wizard ? "Battlemage" : botClass == HeroClass.Warrior ? "Warrior" : "Mechanic";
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
            // skills have their designed cooldowns on both sides; the basic combo is only the filler while all are cooling down
            // (26/12/2026 user: "tất cả skill đều phải cooldown của tui cũng vậy ... chỉ đánh thường sau khi cooldown het skill")
            SkillCooldowns.DevNone = false;
            SkillCooldowns.DesignedCooldowns = true;
            foreach (Monster mob in new List<Monster>(Monster.All)) Destroy(mob.gameObject);
            yield return null;
            Vector2 center = FrostHollowMap.TileFeet(41,39,2f);
            HeroController bot = game.CreateProxyHero(HeroClassDef.Get(botClass),62001,false);
            bot.Retire(); // only its targetable opponent body participates in combat
            bot.PracticeBot=true;
            bot.Rpg.Level=9;
            bot.Rpg.RecomputeStats();
            // both sides fight with the same HP pool (the player's own ~170 HP died to a few real hits while the bot had 2000)
            int duelHp = Mathf.RoundToInt(Mathf.Max(900f,player.AtkStat*25f));
            var stats = new MonsterDef(botName,MonsterDef.FrostSlime.Sheet,
                duelHp,bot.Rpg.Atk,bot.Rpg.Def,42f,9,
                hitW:15f,hitH:22f,bodyHeightPx:240f);
            while (player && bot && player==GameSession.Hero)
            {
                Monster target = Monster.Create(bot.transform.parent,stats,center+Vector2.right*35f,-1);
                p.MaxHp = Mathf.RoundToInt(target.MaxHp); // sparring only (the spawn scales the def HP): RecomputeStats (gear, level) puts the real value back
                player.PracticeReset(center-Vector2.right*35f);
                target.PracticeStart(bot);
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--duel-auto")>=0 && !AutoBattle.On) AutoBattle.Toggle(player); // captures: the player fights on its own
                Debug.Log("[Practice] Ready: "+player.Rpg.Level+" vs "+botName+", skills "+string.Join(",",p.Skills.ToList())+", HP "+target.Hp+", ATK/DEF you "+player.AtkStat.ToString("0")+"/"+player.DefStat.ToString("0")+" bot "+bot.AtkStat.ToString("0")+"/"+target.Def.ToString("0"));
                HeroController.PracticeTaken = 0;
                float roundStart = Time.time;
                while (player && bot && target && !target.IsDying && !player.IsDead)
                {
                    p.Mp = Mathf.Min(p.MaxMp,p.Mp+GameClock.Dt*18f);
                    target.PracticeShow();
                    yield return null;
                }
                if (!bot || !player) yield break;
                ComboProjectile.RetireFor(bot);
                bool won=!player.IsDead;
                Debug.Log("[Practice] Round over in "+(Time.time-roundStart).ToString("0.0")+" s: "+(won ? "you win" : "bot wins")+", you lost "+HeroController.PracticeTaken+" HP to the bot (HP now "+player.Hp.ToString("0")+"), bot HP left "+(target ? target.Hp.ToString("0") : "0"));
                if (target) Destroy(target.gameObject);
                bot.ProxyApply(bot.Position,2,won ? HeroFlags.Dead : 0,won ? HeroPose.Death : HeroPose.Idle,0,0,won ? (byte)0 : (byte)255);
                yield return new WaitForSeconds(3.5f);
                while (player && player.IsDead) yield return null;
            }
        }
    }

    public static partial class SkillDamage
    {
        /// <summary>
        /// Sparring bot (--bot mechanic-duel / battlemage-duel): a strike of the bot's skill also lands on the player when the player's body is in
        /// the shape, with the skill's real damage (bot ATK x Pct x rank, player DEF) at the moment the strike runs. Its monster hits only ever
        /// found the bot's own hidden body; the player took a flat fake 16 % instead (26/12/2026 user: combat "chưa phê").
        /// </summary>
        static void PracticeHitPlayer(SkillDamageCtx ctx, SkillEffect e, Vector2 center, Vector2 dir)
        {
            if (ctx.Hero == null || !ctx.Hero.PracticeBot || e.Pct <= 0f || e.Ally) return;
            HeroController p = GameSession.Hero;
            if (p == null || p.IsDead) return;
            float u = GameConfig.TileUnits;
            Vector2 f = p.Position;
            if (!SkillGeometry.Hits(e.Shape, center.x, center.y, dir.x, dir.y, e.Radius * u, e.AngleDeg, e.Length * u, e.Width * u, f.x - 6f, f.y, f.x + 6f, f.y + 18f)) return;
            bool crit = ctx.CritChance > 0f && Random.value < ctx.CritChance;
            p.TakePracticeHit(CombatMath.Damage(ctx.Atk, e.Pct / 100f * ctx.DamageMul * (crit ? CritMul : 1f), p.DefStat));
        }
    }

    public partial class Monster
    {
        HeroController practiceOpponent;
        float practiceTime, practiceWait=.5f, practiceCast, practiceCastTotal=.55f, practiceBlast, practiceBlastMul=3f;
        const float PracticeSkillWindup=.55f, PracticeSkillFireAt=.25f; // a skill: the warning ring shows ~0.3 s + the first hit time before it lands (player casts are instant)
        int practiceStep, practiceFacing=2, practiceSkillIndex=-1;
        readonly float[] practiceCd = new float[SkillDef.PerClass]; // the bot's own skill cooldowns (s), designed values (BaseCooldownMs)
        const float WarriorLeapDelay = .4f;                // Inferno Crash: the body lands on the aim at the skill's leap time (MoveTiles at 400 ms)

        /// <summary>
        /// Next skill the bot can use now: off cooldown, the player within its reach, strongest (highest index) first. -1 = none (basic combo).
        /// NearestEnemy / LowestAlly skills are skipped: they would search a monster, i.e. the bot's own hidden body.
        /// </summary>
        int PracticeReadySkill(float distance)
        {
            if (practiceOpponent.Rpg==null) return -1;
            float u=GameConfig.TileUnits;
            for (int i=SkillDef.PerClass-1;i>=0;i--)
            {
                if (practiceCd[i]>0) continue;
                SkillDef d=SkillTable.Get(practiceOpponent.Rpg.ClassId,i);
                if (d==null || d.Targeting==SkillTargeting.NearestEnemy || d.Targeting==SkillTargeting.LowestAlly) continue;
                float area; int ms;
                bool hasArea=PracticeSkillArea(practiceOpponent,i,out area,out ms);
                float reach;
                switch (d.Targeting)
                {
                    case SkillTargeting.Self: reach=88f; break;
                    case SkillTargeting.Ground: reach=(d.CastRange>0 ? d.CastRange*u : 88f)+(hasArea ? area*.5f : 8f); break;
                    default: reach=hasArea ? area : 40f; break; // Facing / AroundSelf: the strike's own size (legacy skills: close)
                }
                if (distance<=reach) return i;
            }
            return -1;
        }
        bool practiceFired, practiceMoving, practiceSkillCast;
        float practiceFireAt=.32f;  // fire when this much of the cast (skill or combo step) is left
        float practiceLeap;
        Vector2 practiceAim;

        bool PracticeMelee => practiceOpponent != null && practiceOpponent.Class.Id == HeroClass.Warrior;

        /// <summary>Warrior combo swing (no bolt): the player in reach in front of the bot takes the same flat hit a bot bolt deals.</summary>
        void PracticeMeleeSwing(HeroController hero)
        {
            Vector2 d = hero.Position - Feet;
            if (d.magnitude > 30f) return;
            hero.TakePracticeHit(practiceOpponent.PracticeComboDamage(hero)); // no 0.5 s invuln: Warrior swings come every 0.32 s, every 2nd was lost
        }

        /// <summary>The bot casts at the player's best skill rank (it used rank 2 against the player's rank 10).</summary>
        static int PracticeRank()
        {
            var h = GameSession.Hero;
            int best = 1;
            if (h != null && h.Rpg != null) for (int i = 0; i < 8; i++) best = Mathf.Max(best, h.Rpg.Skills[i]);
            return best;
        }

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
            practiceOpponent.ProxyApply(Feet,practiceFacing,flags,pose,casting ? (practiceSkillCast ? 4 : practiceStep) : 0,
                casting ? 1-practiceCast/practiceCastTotal : 0,(byte)Mathf.Clamp(255f*hp/MaxHp,1f,255f));
        }

        // Step 4 = a skill on the spot the player stood when the bot chose it: a red warning ring the size of the skill's damage area shows from
        // then until its first hit lands, so the player can step out (26/12/2026 user: combat "chưa phê", the skill hit was a flat fake 16 %).
        int PracticeSkill(HeroController bot) { return Mathf.Max(0,practiceSkillIndex); } // chosen by PracticeReadySkill

        /// <summary>Radius (units) and ms to the first damaging strike of skill `index` of the bot; false = it deals no area damage (fake blast instead).</summary>
        static bool PracticeSkillArea(HeroController bot, int index, out float radius, out int firstMs)
        {
            radius=0; firstMs=int.MaxValue;
            SkillDef def=bot.Rpg!=null ? SkillTable.Get(bot.Rpg.ClassId,index) : null;
            if (def==null) return false;
            foreach (SkillEffect e in def.Effects)
            {
                if (e.Pct<=0f || e.Ally) continue;
                float r=Mathf.Max(e.Radius,Mathf.Max(e.Length,e.Width)*.5f)*GameConfig.TileUnits;
                radius=Mathf.Max(radius,r);
                firstMs=Mathf.Min(firstMs,e.AtMs);
            }
            return radius>0;
        }

        void PracticeMove(float dt)
        {
            var hero=GameSession.Hero;
            practiceMoving=false;
            if (!hero || hero.IsDead || dt<=0) return; // fights from the start (26/12: it used to wait until the player hit it first)
            practiceTime+=dt;
            for (int i=0;i<practiceCd.Length;i++) if (practiceCd[i]>0) practiceCd[i]-=dt;
            Vector2 offset=hero.Position-Feet;
            float distance=offset.magnitude;
            if (practiceBlast>0 && (practiceBlast-=dt)<=0 && Vector2.Distance(hero.Position,practiceAim)<28f)
                hero.TakePracticeHit(CombatMath.Damage(practiceOpponent.AtkStat,practiceBlastMul,hero.DefStat)); // hand-made skill (Earth Break, Blade Cyclone): its whole chain as one blow
            if (practiceLeap>0 && (practiceLeap-=dt)<=0) { x=practiceAim.x; y=practiceAim.y; } // Warrior Inferno Crash lands: its crater is around the body
            if (practiceCast>0)
            {
                practiceCast-=dt;
                if (!practiceFired && practiceCast<=practiceFireAt)
                {
                    practiceFired=true;
                    var bot=practiceOpponent;
                    bot.PracticeComboStep=practiceStep;
                    if (practiceSkillCast)
                    {
                        // aim stays where the warning ring was put: the player can step out of it
                        int skill=PracticeSkill(bot);
                        bot.PlaySkillFx(skill,PracticeRank(),Time.frameCount,practiceAim);
                        if (PracticeMelee && skill==6) practiceLeap=WarriorLeapDelay;
                        float r; int ms;
                        SkillDef sd=SkillTable.Get(bot.Rpg.ClassId,skill);
                        if (!PracticeSkillArea(bot,skill,out r,out ms) && sd!=null && sd.Legacy!=default(LegacySkill)) // hand-made timeline (monster hits only): a flat blast
                        {
                            practiceBlast=.6f;
                            // designed chain totals (LegacySkillNumbers comments): Earth Break 880 %, Blade Cyclone 1080 %, others ~600 %
                            practiceBlastMul=(sd.Legacy==LegacySkill.EarthBreak ? 8.8f : sd.Legacy==LegacySkill.BladeCyclone ? 10.8f : 6f)*sd.DamageMul(PracticeRank());
                            ShockRing.Spawn(practiceAim,28f,.6f,Color.red,UltimateFx.GroundFxOrder+6,1f,.9f);
                        }
                    }
                    else if (PracticeMelee) PracticeMeleeSwing(hero);
                    else
                    {
                        Vector2 from=Feet+Vector2.up*7;
                        Vector2 aim=practiceAim+Vector2.up*7-from;
                        bot.PlayBoltFx(practiceStep,from,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg,practiceStep==4,0);
                    }
                }
                return;
            }
            practiceFacing= Mathf.Abs(offset.y)>Mathf.Abs(offset.x) ? (offset.y>0 ? 1 : 0) : (offset.x>0 ? 3 : 2);
            practiceWait-=dt;
            bool melee=PracticeMelee;
            int ready=practiceWait<=0 ? PracticeReadySkill(distance) : -1;
            if (practiceWait<=0 && (ready>=0 || distance<(melee ? 30 : 88)))
            {
                practiceFired=false;
                practiceAim=hero.Position;
                practiceSkillCast=ready>=0;
                if (practiceSkillCast)
                {
                    // skills back to back, each on its designed cooldown; the combo only while all are cooling down
                    practiceSkillIndex=ready;
                    SkillDef sd=SkillTable.Get(practiceOpponent.Rpg.ClassId,ready);
                    practiceCd[ready]=Mathf.Max(2f,sd.BaseCooldownMs/1000f);
                    Debug.Log("[Practice] bot casts "+sd.Name+" (cooldown "+practiceCd[ready].ToString("0.#")+" s, distance "+distance.ToString("0")+")");
                    bool self=sd.Targeting==SkillTargeting.Self;
                    practiceCastTotal=practiceCast=self ? .45f : PracticeSkillWindup;
                    practiceFireAt=self ? .1f : PracticeSkillFireAt;
                    practiceWait=Mathf.Clamp(Mathf.Max(sd.CastLockMs,sd.AfterCastMs)/1000f,.25f,.7f);
                    practiceStep=0; // the combo starts over after a skill
                    if (self || sd.Targeting==SkillTargeting.AroundSelf) practiceAim=Feet; // Whirlwind: the ring is around the bot
                }
                else
                {
                    // the real combo timing of the bot's class (windup / active / recover of ComboConfigs): it used a flat 0.55 s cast + 0.74 s
                    // wait per hit, ~4x slower than a Warrior's real combo (26/12/2026 user: "mechanic ... nhanh qua thi phai hoac warrior cham qua")
                    practiceStep=practiceStep%4+1;
                    ComboHit h=practiceOpponent.Class.Hits[Mathf.Min(practiceStep,practiceOpponent.Class.Hits.Length)-1];
                    practiceCastTotal=practiceCast=h.TotalMs/1000f;
                    practiceFireAt=(h.ActiveMs+h.RecoverMs)/1000f; // fires when the windup ends
                    practiceWait=.04f; // chains straight into the next combo like a player holding attack (was .45 s after the finisher)
                }
                float r; int ms;
                if (practiceSkillCast && PracticeSkillArea(practiceOpponent,PracticeSkill(practiceOpponent),out r,out ms))
                {
                    float warn=PracticeSkillWindup-PracticeSkillFireAt+ms/1000f; // until the first hit lands
                    ShockRing.Spawn(practiceAim,r,warn,new Color(1f,.15f,.1f,.85f),UltimateFx.GroundFxOrder+6,.72f,.95f);
                    ShockRing.Spawn(practiceAim,r,warn,new Color(1f,.35f,.2f,.6f),UltimateFx.GroundFxOrder+5,.72f,.05f); // inner ring grows to the edge = time left
                }
                return;
            }
            Vector2 dir=offset.normalized;
            Vector2 move=dir*(melee ? (distance>22 ? 1.25f : distance<12 ? -.74f : 0) : (distance>64 ? 1.25f : distance<35 ? -.74f : 0))
                + new Vector2(-dir.y,dir.x)*(.48f*Mathf.Sin(practiceTime*1.8f));
            bool bx,by;
            Vector2 next=FrostHollowMap.Move(Feet,move.x*dt*def.Speed,move.y*dt*def.Speed,def.HitW,def.HitH,out bx,out by);
            practiceMoving=(next-Feet).sqrMagnitude>.0001f;
            x=next.x; y=next.y;
        }
    }
}
