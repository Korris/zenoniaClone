using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    public partial class HeroController
    {
        internal Sprite ClockPose;
        internal Vector2 ClockLens;
        internal float ArcDrive;
        internal void AimClockHammer(int ms,int fire)
        {
            if(ms>=790) return;
            ArcDrive=Mathf.SmoothStep(0,1,(ms-fire+143)/124f)*(1-Mathf.SmoothStep(0,1,(ms-641)/146f));
        }
        internal float ClockPoseUntil;
        internal int ClockFacing;
    }

    // These casts have persistent world anchors, separate from the hero's current position.
    sealed class ClockworkCast
    {
        readonly SkillContext ctx;
        readonly SkillEffect effect;
        readonly ClockworkView view;
        readonly RocketDashView dash;
        readonly FortuneView fortune;
        readonly int result;
        float travelled;
        public void Release() { dash?.Release(); fortune?.Release(); }
        readonly Vector2 center;
        readonly Monster[] struck = new Monster[3];
        int count;
        System.Collections.Generic.Dictionary<Monster,(float start,float angle,float distance)> orbits;
        Vector2 first;
        bool released;

        public static bool Handles(SkillDef d) => d.Class=="mechanic" &&
            (d.Index==1 || d.Index==2 || d.Index==3 || d.Index==4 || d.Index==7 || d.Id==FortuneMachine.Id);

        public ClockworkCast(SkillContext c, Transform root)
        {
            ctx=c;
            if((c.Def.Index==1 || c.Def.Index==7) && c.Authority) c.Body.Face(c.Dir);
            effect=c.Def.Effects[0];
            center=c.Ground ?? c.CastFrom;
            if(c.Def.Id==FortuneMachine.Id)
            {
                result=FortuneMachine.Result(c.Seed%100);
                if(c.View) fortune=new FortuneView(root,c,center,result);
            }
            else if (c.View && c.Def.Index==4) dash=new RocketDashView(c,root);
            else if (c.View) view=new ClockworkView(c,root,center);
        }

        // Fortune Machine's laser: the circle round the aim point AND the beam the machine fires sideways, from the muzzle to just past
        // the circle (the picture, FortuneView.BeamReach). Before 22/12/2026 only the circle hurt, so monsters inside the beam took nothing.
        const float BeamWidthTiles = 5f;
        static readonly HashSet<Monster> beamSkip = new HashSet<Monster>();
        void FortuneStrike(SkillDamageCtx damage)
        {
            beamSkip.Clear();
            foreach (Monster m in SkillDamage.Area(damage,effect,center,ctx.Dir)) beamSkip.Add(m);
            Vector2 muzzle=FortuneView.Muzzle(ctx.CastFrom,center,out float sign);
            var beam=new SkillEffect { Kind=EffectKind.Strike, Shape=AreaShape.Line, Pct=effect.Pct, AtMs=effect.AtMs,
                Length=FortuneView.BeamReach(ctx.CastFrom,center)/GameConfig.TileUnits, Width=BeamWidthTiles, Status=effect.Status };
            SkillDamage.Area(damage,beam,muzzle,new Vector2(sign,0),1f,beamSkip);
            beamSkip.Clear();
        }

        public bool Tick(int ms)
        {
            view?.Draw(ms);
            switch(ctx.Def.Index)
            {
                case FortuneMachine.Slot:
                    fortune?.Draw(ms);
                    if(!released && ms>=effect.AtMs)
                    {
                        released=true;
                        var damage=ctx.Dmg;
                        damage.DamageMul*=FortuneMachine.Percent(result)/effect.Pct;
                        if(ctx.Authority)
                        {
                            if(ctx.Body.IsLocal)
                                SkillHitContext.DuringImpact(FortuneMachine.Id, () => FortuneStrike(damage));
                            else FortuneStrike(damage);
                        }
                    }
                    return ms>=FortuneMachine.EndMs;
                case 1:
                    while(count<3 && ms>=effect.AtMs+count*135) Arc();
                    return ms>=1360;
                case 2:
                    while(count<4 && ms>=effect.AtMs+count*1000)
                    {
                        foreach(var ally in SkillAim.Heroes(ctx.Body))
                        {
                            if (!ally || ally.IsDead || !PartyAllies.Are(ctx.Body.Hero,ally) ||
                                (ally.Position-center).sqrMagnitude>Mathf.Pow(effect.Radius*ctx.Units,2)) continue;
                            SkillSupport.HealOne(ctx,ally,ctx.Pct(effect)*.01f*ctx.Body.SupportAtk);
                            view?.Heal(ally.Position,ms);
                        }
                        count++;
                    }
                    return ms>=5020;
                case 3:
                    if(ctx.Authority && ms>=MagnetOrbit.StartMs && ms<effect.AtMs)
                    {
                        orbits ??= new System.Collections.Generic.Dictionary<Monster,(float,float,float)>();
                        float p=(ms-MagnetOrbit.StartMs)/(float)MagnetOrbit.DurationMs;
                        float reach=effect.Radius*ctx.Units;
                        foreach(var mob in Monster.All)
                        {
                            if(!mob || mob.IsDying) continue;
                            Vector2 delta=mob.Center-center;
                            float distance=delta.magnitude;
                            if(distance>reach+.01f) { orbits.Remove(mob); continue; }
                            if(!orbits.TryGetValue(mob,out var entry))
                            {
                                float a=distance<.01f ? orbits.Count*2.4f : Mathf.Atan2(delta.y,delta.x);
                                orbits[mob]=entry=(p,a,distance);
                            }
                            float local=(p-entry.start)/(1f-entry.start);
                            float angle=entry.angle-2*Mathf.PI*(MagnetOrbit.Turns(p)-MagnetOrbit.Turns(entry.start));
                            float squash=Mathf.Lerp(1f,.72f,local*4);
                            Vector2 radial=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)*squash);
                            // Consume this sample on the next collision-checked movement step.
                            mob.PullToward(center+radial*MagnetOrbit.Radius(entry.distance,local),2*reach,1f);
                        }
                    }
                    if(!released && ms>=effect.AtMs)
                    {
                        released=true;
                        if(ctx.Authority)
                            foreach(var m in SkillDamage.Area(ctx.Dmg,effect,center,ctx.Dir))
                                if(m && !m.IsDying) m.ApplyStatus(new StatusSpec(StatusKind.Slow,30f,2000),ctx.Body.Hero);
                        view?.Burst();
                    }
                    return ms>=2700;
                case 4:
                    // Drive movement and the landing hit from one clock. Resolve the final partial step
                    // before sampling the feet, including on frames that skip past the brake.
                    if(ctx.Authority && ms>=effect.AtMs && !released)
                    {
                        float u=Mathf.Clamp01((ms-effect.AtMs)/(float)effect.DurationMs);
                        float distance=effect.MoveTiles*ctx.Units*(1-(1-u)*(1-u));
                        while(distance-travelled>.0001f)
                        {
                            float step=Mathf.Min(3f,distance-travelled);
                            Vector2 dest=MapRegistry.Current.Move(ctx.Feet,ctx.Dir.x*step,ctx.Dir.y*step,
                                HeroSkillBody.BoxW,HeroSkillBody.BoxH,out _,out _);
                            ctx.Body.Hero.Teleport(dest,ctx.Body.Facing);
                            travelled+=step;
                        }
                    }
                    dash?.Draw(ms);
                    var slam=ctx.Def.Effects[1];
                    if(!released && ms>=slam.AtMs)
                    {
                        released=true;
                        if(ctx.Authority) SkillDamage.Area(ctx.Dmg,slam,ctx.Feet,ctx.Dir);
                    }
                    return ms>=1120;
                default:
                    if(!released && ms>=effect.AtMs)
                    {
                        released=true;
                        if(ctx.Authority) SkillDamage.Area(ctx.Dmg,effect,center,ctx.Dir);
                        view?.Burst();
                        if(ctx.View && ctx.Body.IsLocal) CameraFollow.Kick(3.2f,130f);
                    }
                    return ms>=2620;
            }
        }

        void Arc()
        {
            Monster best=count==0 ? ctx.Target : null;
            Vector2 from=count==0 ? ctx.CastFrom : first;
            float reach=ctx.Def.TargetRange*ctx.Units;
            if(!best || best.IsDying || (best.Center-ctx.CastFrom).magnitude>reach)
            {
                best=null;
                float nearest=reach*reach;
                foreach(var m in Monster.All)
                {
                    if(!m || m.IsDying || m.Hp<=0 || System.Array.IndexOf(struck,m)>=0 ||
                        (m.Center-ctx.CastFrom).sqrMagnitude>reach*reach) continue;
                    float d=(m.Center-from).sqrMagnitude;
                    if(d<nearest) { nearest=d; best=m; }
                }
            }
            if(!best) { count=3; return; }
            if(count==0) first=best.Center;
            else if(struck[0] && !struck[0].IsDying) from=first=struck[0].Center;
            struck[count]=best;
            view?.Zap(from,best,count);
            count++;
            if(ctx.Authority) SkillDamage.Single(ctx.Dmg,effect,best,from,(best.Center-from).normalized);
        }
    }
}
