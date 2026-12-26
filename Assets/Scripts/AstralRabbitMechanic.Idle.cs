using UnityEngine;

namespace ZenoniaProto
{
    sealed partial class AstralRabbitMechanic
    {
        SpriteRenderer toy;
        Material toyPaint;
        float restTime, nextTrick = 5;
        bool snack;
        static readonly int Face = Shader.PropertyToID("_RabbitFace");
        static readonly int Toy = Shader.PropertyToID("_RabbitToy");

        static float Ramp(float t,float a,float b) => Mathf.SmoothStep(0,1,(t-a)/(b-a));
        static float Hold(float t,float a,float b,float c,float d) => Ramp(t,a,b)-Ramp(t,c,d);

        // Coordinates match the painted front pose, measured from the atlas top left.
        void Prop(float kind,Vector2 point,float size,float angle,float t)
        {
            if (size < 1) return;
            if (!toy)
            {
                toy=ProceduralSprites.Child(body.transform,"Pocket invention",ProceduralSprites.White(false));
                toyPaint=new Material(material.shader);
                toy.sharedMaterial=toyPaint;
            }
            toy.enabled=true;
            toy.sortingOrder=body.sortingOrder+1;
            float k=1.16f/ppu;
            toy.transform.localPosition=new Vector3(point.x-233,383-point.y,0)*k;
            toy.transform.localScale=Vector3.one*(size*k);
            toy.transform.localRotation=Quaternion.Euler(0,0,angle);
            toyPaint.SetVector(Toy,new Vector4(kind,t,0,0));
        }

        void DrawIdle(bool resting,ref float breath,ref float lift)
        {
            if (toy) toy.enabled=false;
            material.SetVector(Face,Vector4.zero);
            if (!resting) { restTime=0; nextTrick=5; return; }
            restTime+=Time.deltaTime;
            float t=restTime-nextTrick;
            if (t<0) return;
            if (t>=2.65f)
            {
                snack=!snack;
                nextTrick=restTime+7;
                return;
            }
            float power=Hold(t,0,.22f,.32f,.59f);
            material.SetVector("_Core",new Vector4(333,173,0,power*.86f));
            Vector2 cog=Core[0];
            if (!snack)
            {
                // A wind-up firefly circles the lens, alights on the nose and darts away.
                float fly=Ramp(t,.22f,1.29f), away=Ramp(t,1.72f,2.48f);
                float wink=Hold(t,1.33f,1.43f,2.03f,2.14f);
                float tilt=Hold(t,.45f,.94f,1.02f,1.33f)-.8f*Hold(t,1.76f,2.12f,2.23f,2.61f);
                float twitch=Mathf.Sin(25*t)*Hold(t,1.23f,1.37f,1.65f,1.98f);
                material.SetVector(Face,new Vector4(wink,0,tilt,.65f*twitch));
                Vector2 pos=Vector2.Lerp(cog,new Vector2(234,158),fly);
                pos+=new Vector2(54,-101)*Mathf.Sin(fly*Mathf.PI);
                pos+=new Vector2(-155*away,-144*away+14*Mathf.Sin(away*10));
                Prop(1,pos,(71-38*Hold(t,.93f,1.28f,1.74f,2.1f))*Hold(t,.22f,.54f,2.13f,2.48f),16*Mathf.Sin(t*8),t);
            }
            else
            {
                // Spring-loaded carrot, a little catch, two chews, then a heart.
                float u=Mathf.Clamp01((t-.34f)/.86f);
                float chew=Hold(t,1.23f,1.33f,1.84f,2.15f);
                float delight=Hold(t,1.15f,1.24f,2.19f,2.44f);
                float catchJump=Mathf.Clamp01((t-.99f)/.39f);
                lift+=4*catchJump*(1-catchJump)*42*1.16f/ppu;
                breath+=-.055f*Hold(t,.72f,.94f,.98f,1.11f)-.04f*Hold(t,1.27f,1.39f,1.41f,1.56f);
                float ears=Hold(t,.32f,.5f,.96f,1.18f)-.68f*chew*Mathf.Cos((t-1.3f)*16);
                material.SetVector(Face,new Vector4(delight,delight,.75f*Hold(t,.25f,.52f,.8f,1.08f),ears));
                Vector2 pos=Vector2.Lerp(cog,new Vector2(234,163),u);
                pos.y-=4*u*(1-u)*211;
                Prop(2,pos,105*Hold(t,.34f,.49f,1.10f,1.30f),355*u-15,t);
                float heart=Ramp(t,1.47f,2.57f);
                Prop(3,new Vector2(139-13*heart,116-95*heart),57*Hold(t,1.47f,1.67f,2.18f,2.57f),12,t);
            }
        }
    }
}
