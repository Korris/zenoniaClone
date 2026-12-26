using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    public partial class HeroController
    {
        internal GearbreakerFx HammerCast;
    }

    // The scheduled area strike, not a second cosmetic timer, starts the impact.
    public sealed class GearbreakerFx : MonoBehaviour
    {
        const float Contact = SkillTable.GearbreakerImpactMs * .001f;
        const string AudioRoot = "mechanic/AK_SFX_MC01_";
        static Sprite plane, burst;
        HeroController hero;
        SpriteRenderer flash;
        Material field, impactArt;
        float time, radius;
        bool swung, landed, echo;
        bool anchored;
        Vector2 casterAtImpact;
        int facing;
        public int Facing => facing;
        public int Pose => landed ? 2 : time < .18f ? -1 : time < .30f ? 0 : 1;
        public float Charge => landed ? 1f : Mathf.SmoothStep(.4f,1f,time/.15f);

        public static void Begin(SkillContext ctx)
        {
            var go = new GameObject("Gearbreaker");
            var owner = ctx.Body.Hero;
            go.transform.SetParent(owner.transform.parent,false);
            go.transform.position = ctx.Feet;
            var fx = go.AddComponent<GearbreakerFx>();
            fx.hero = owner;
            fx.facing = owner.Facing;
            owner.HammerCast = ctx.HammerFx = fx;
            // Visual envelope, independent of SkillDamage's 2.4 tile range.
            fx.radius = ctx.Def.Effects[0].Radius * ctx.Units * 1.38f;
            GameSfx.Play(AudioRoot+"charge_v01",.67f);
            if (!plane)
            {
                var t = Texture2D.whiteTexture;
                plane = Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),t.width,0,SpriteMeshType.FullRect);
            }
            int order = GameConfig.OrderBase(ctx.Feet.y);
            var shader = Resources.Load<Shader>("Shaders/Gearbreaker");
            if (shader && shader.isSupported)
            {
                var ground = ProceduralSprites.Child(go.transform,"Escapement",plane);
                ground.sortingOrder = order - 2;
                ground.transform.localScale = Vector3.one * (fx.radius * 3.2f);
                ground.sharedMaterial = fx.field = new Material(shader);
                fx.field.SetFloat("_Side",fx.facing == 2 ? -1 : 1);
                fx.field.SetFloat("_Beat",-Contact);
            }
            if (!burst)
            {
                var t = Resources.Load<Texture2D>("Sprites/classes/mechanic/skills/gearbreaker/impact");
                if (t) burst = Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.325f),t.width,0,SpriteMeshType.FullRect);
            }
            fx.flash = ProceduralSprites.Child(go.transform,"Core",burst);
            if (fx.field)
            {
                fx.flash.sharedMaterial = fx.impactArt = new Material(shader);
                fx.impactArt.SetFloat("_ImpactArt",1f);
            }
            fx.flash.sortingOrder = order - 1;
            fx.flash.enabled = false;
        }

        public static void Impact(SkillContext ctx, Vector2 center)
        {
            var fx = ctx.HammerFx;
            if (!fx) return;
            fx.landed = true;
            fx.time = 0;
            fx.casterAtImpact = fx.hero.Position;
            fx.transform.position = center;
            fx.flash.enabled = true;
            fx.Render();
            GameSfx.Play(AudioRoot+"impact_v01",1f);
            if (ctx.Body.IsLocal) CameraFollow.Kick(4f,110f);
        }

        // Freeze the column, cog and aftershock at one world point on the first contact frame.
        internal void AnchorImpact(Vector2 point)
        {
            if (!landed || anchored) return;
            anchored = true;
            transform.position = point;
        }

        void Update()
        {
            time += GameClock.Dt;
            if (!hero || (!landed && (hero.IsDead || time > Contact + .3f)) || (landed && time >= .95f))
            {
                Destroy(gameObject);
                return;
            }
            if (!landed)
            {
                transform.position = hero.Position;
                if (!swung && time >= .2f) { swung = true; GameSfx.Play(AudioRoot+"swing_v01",.82f); }
            }
            else
            {
                if ((time > .22f || hero.IsBasicAttacking || (hero.Position-casterAtImpact).sqrMagnitude > 1f)
                    && hero.HammerCast == this) hero.HammerCast = null;
                if (!echo && time >= .17f) { echo = true; GameSfx.Play(AudioRoot+"aftershock_v01",.72f); }
            }
            Render();
        }

        void Render()
        {
            if (field) field.SetFloat("_Beat",landed ? time : Mathf.Min(-.001f,time - Contact));
            if (!landed) return;
            float rise = 1f - Mathf.Pow(1f - Mathf.Clamp01(time/.085f),3f);
            flash.transform.localScale = Vector3.one * (radius * (1.35f + 1.28f*rise + .7f*time));
            flash.color = new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.11f,.38f,time)));
        }

        void OnDestroy()
        {
            if (hero && hero.HammerCast == this) hero.HammerCast = null;
            if (field) Destroy(field);
            if (impactArt) Destroy(impactArt);
        }
    }
}
