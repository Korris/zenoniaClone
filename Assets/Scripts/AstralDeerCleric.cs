using UnityEngine;

namespace ZenoniaProto
{
    // Feet are anchored independently of the staff, antlers and moving hem.
    sealed class AstralDeerCleric
    {
        readonly Sprite[] poses = new Sprite[24];
        readonly SpriteRenderer body;
        readonly Material paint;
        readonly float unit;
        float gait, rest, next = 5f;
        bool dozing;
        SpriteRenderer[] sleepMarks;
        Sprite sleepGlyph;

        // Tiny rounded, inked Zs in world space, independent of UI fonts and shadows.
        void SleepMarks(float t)
        {
            if(t<.48f || t>=1.98f)
            {
                if(sleepMarks!=null) foreach(var mark in sleepMarks) mark.enabled=false;
                return;
            }
            if(sleepMarks==null)
            {
                const int side=80;
                var tex=new Texture2D(side,side,TextureFormat.RGBA32,true);
                tex.wrapMode=TextureWrapMode.Clamp;
                var pixels=new Color32[side*side];
                for(int y=0;y<side;y++)
                for(int x=0;x<side;x++)
                {
                    var p=new Vector2(x-39.5f,y-39.5f);
                    float along=Mathf.Clamp((p.x+p.y)*.5f,-23,23);
                    float diagonal=(p-Vector2.one*along).magnitude;
                    float bar=new Vector2(Mathf.Max(0,Mathf.Abs(p.x)-23),Mathf.Abs(p.y)-23).magnitude;
                    float d=Mathf.Min(bar,diagonal);
                    Color fill=Color.Lerp(new Color(.54f,.81f,1),Color.white,y/65f);
                    Color c=Color.Lerp(fill,new Color(.26f,.18f,.39f),Mathf.SmoothStep(0,1,d-6));
                    c.a=Mathf.Clamp01(11-d);
                    pixels[y*side+x]=c;
                }
                tex.SetPixels32(pixels);
                tex.Apply(true,true);
                sleepGlyph=Sprite.Create(tex,new Rect(0,0,side,side),Vector2.one*.5f,side);
                sleepMarks=new SpriteRenderer[3];
                for(int i=0;i<3;i++)
                    sleepMarks[i]=ProceduralSprites.Child(body.transform,"Sleep",sleepGlyph);
            }
            for(int i=0;i<3;i++)
            {
                float age=t-.48f-i*.25f;
                var mark=sleepMarks[i];
                mark.enabled=age>0;
                if(!mark.enabled) continue;
                float appear=Mathf.SmoothStep(0,1,age/.18f);
                float fade=Mathf.SmoothStep(0,1,(1.98f-t)/.16f);
                mark.color=new Color(1,1,1,appear*fade);
                mark.sortingOrder=body.sortingOrder+1;
                var tr=mark.transform;
                tr.localScale=Vector3.one*((34+10*i)*unit*(.65f+.35f*appear));
                tr.localPosition=new Vector3(-103-31*i-8*Mathf.Sin(age*4),227+39*i+age*20,0)*unit;
                tr.localRotation=Quaternion.Euler(0,0,10*Mathf.Sin(age*5+i));
            }
        }

        public AstralDeerCleric(SpriteRenderer renderer, Texture2D sheet, float ppu, Shader shader)
        {
            body = renderer;
            unit = 1.51f / ppu;
            paint = new Material(shader);
            body.sharedMaterial = paint;
            void Frame(int i, int x, int y, int endX, int endY, int foot, int sole)
            {
                var rect = new Rect(x, sheet.height-endY, endX-x, endY-y);
                var pivot = new Vector2((foot-x)/rect.width, (endY-sole)/rect.height);
                poses[i] = Sprite.Create(sheet,rect,pivot,1/unit,0,SpriteMeshType.FullRect);
            }
            Frame(0,50,0,274,309,159,294);
            Frame(1,370,0,577,309,473,291);
            Frame(2,675,0,897,309,787,291);
            Frame(3,982,0,1212,309,1098,294);
            Frame(4,58,309,273,616,160,605);
            Frame(5,363,309,579,616,472,604);
            Frame(6,673,309,895,616,784,602);
            Frame(7,953,309,1244,616,1066,601);
            Frame(8,52,616,263,932,159,921);
            Frame(9,367,616,574,932,473,919);
            Frame(10,680,616,890,932,787,919);
            Frame(11,964,616,1240,932,1076,919);
            Frame(12,48,932,290,1254,159,1238);
            Frame(13,366,932,580,1254,473,1238);
            Frame(14,672,932,893,1254,786,1238);
            var nap=Resources.Load<Texture2D>("Sprites/astral-kin/cleric-deer-doze");
            // This sheet has taller cells. Match the standing height and pin both heels.
            void Doze(int i,int foot,int sole)
            {
                int row=i/3;
                var rect=new Rect(foot-184,nap.height-418*(row+1),368,418);
                var pivot=new Vector2(.5f,(418*(row+1)-sole)/418f);
                poses[15+i]=Sprite.Create(nap,rect,pivot,368f/(290*unit),0,SpriteMeshType.FullRect);
            }
            Doze(0,236,374); Doze(1,622,374); Doze(2,1026,374);
            Doze(3,232,790); Doze(4,611,790); Doze(5,1011,790);
            Doze(6,230,1213); Doze(7,624,1213); Doze(8,1027,1213);
            body.sprite = poses[0];

        }

        static float Pulse(float t,float start,float duration)
        {
            float u = Mathf.Clamp01((t-start)/duration);
            return 4*u*(1-u);
        }

        public void Draw(HeroController hero,bool moving)
        {
            int dir = hero.Facing;
            int row = dir==0 ? 0 : dir==1 ? 8 : 4;
            int frame = row;
            float y=0, x=0, turn=0, stretch=1, light=0;
            bool attacking = hero.IsBasicAttacking;
            bool still = !moving && !attacking && !hero.IsCasting && !hero.IsDead && hero.Riding==null;
            if (!still || row!=0) { rest=0; next=5; }
            if (!moving || attacking) gait=0;
            if (attacking)
            {
                float t = hero.BasicAttackProgress;
                bool ready = hero.BasicAttackPhase == ComboPhase.Windup;
                bool release = hero.BasicAttackPhase == ComboPhase.Active || (!ready && t<.81f);
                if (release) frame=row+3;
                else if (ready && row==0) frame=12;
                float recoil = ready ? -Mathf.SmoothStep(0,1,t*4) : release ? 1-Mathf.SmoothStep(0,1,(t-.45f)*2.8f) : 0;
                if (row==4) { x=5*recoil; turn=-2.6f*recoil; }
                stretch=1+.039f*recoil*(row==0?-1:1);
                light=release ? 1-Mathf.SmoothStep(0,1,(t-.45f)*3) : ready ? Mathf.Clamp01(t*3) : 0;
            }
            else if (moving)
            {
                gait=Mathf.Repeat(gait+Time.deltaTime/.55f,1);
                int phase=(int)(4*gait);
                frame+=phase==0 ? 1 : phase==2 ? 2 : 0;
                y=7*Mathf.Pow(Mathf.Sin(gait*2*Mathf.PI),2);
                turn=1.3f*Mathf.Sin(gait*2*Mathf.PI);
            }
            else if (still)
            {
                stretch+=.011f*Mathf.Sin(Time.time*3.35f);
                if (row==0)
                {
                    rest+=Time.deltaTime;
                    float t=rest-next;
                    if (t>=(dozing ? 3.06f : 2.65f)) { dozing=!dozing; next=rest+7; }
                    else if (t>=0 && dozing)
                    {
                        // Yawn, nod twice, lose the grip, catch and recover.
                        frame=t<.21f ? 15 : t<.59f ? 16 : t<.82f ? 17 :
                              t<1.13f ? 18 : t<1.34f ? 17 : t<1.63f ? 18 :
                              t<1.98f ? 19 : t<2.12f ? 20 : t<2.24f ? 21 :
                              t<2.61f ? 22 : 23;
                        stretch+=.023f*Pulse(t,.18f,.49f)-.035f*Pulse(t,.71f,.56f)
                            -.046f*Pulse(t,1.34f,.76f)-.034f*Pulse(t,2.38f,.22f);
                        turn=-1.8f*Pulse(t,.7f,.55f)-2.7f*Pulse(t,1.31f,.87f)
                            +1.6f*Pulse(t,2.19f,.27f);
                        y=14*Pulse(t,2.10f,.31f);
                    }
                    else if (t>=0)
                    {
                        // Butterfly surprise, a startled hop and two small giggles.
                        if(t>.32f && t<1.26f) frame=13;
                        if(t>=1.26f && t<2.39f) frame=14;
                        y=16*Pulse(t,.33f,.38f);
                        turn=-4*Pulse(t,.52f,.74f)+2*Pulse(t,1.31f,.86f);
                        stretch-=.047f*(Pulse(t,1.32f,.36f)+Pulse(t,1.74f,.34f));
                    }
                }
            }
            SleepMarks(dozing && still && row==0 ? rest-next : -1);
            body.sprite=poses[frame];
            float sign=dir==2 ? -1 : 1;
            var tr=body.transform;
            tr.localPosition=new Vector3(sign*x*unit,y*unit,0);
            tr.localRotation=Quaternion.Euler(0,0,sign*turn);
            tr.localScale=new Vector3(sign,stretch,1);
            Rect r=body.sprite.rect;
            paint.SetVector("_InkPad",new Vector4(0,0,(frame>=15 ? 368f : 290f)/body.sprite.texture.height,.6f));
            paint.SetVector("_Frame",new Vector4(r.xMin,r.yMin,r.xMax,r.yMax)/1254f);
            paint.SetVector("_Deer",new Vector4(frame,light,0,0));
        }

        /// <summary>The idle-down pose, standing still (menu portrait, HeroPortraitView): pose 0 with its own ink / frame settings, no gait, no doze.</summary>
        public void ShowStill()
        {
            body.sprite=poses[0];
            var tr=body.transform;
            tr.localPosition=Vector3.zero; tr.localRotation=Quaternion.identity; tr.localScale=Vector3.one;
            Rect r=body.sprite.rect;
            paint.SetVector("_InkPad",new Vector4(0,0,290f/body.sprite.texture.height,.6f));
            paint.SetVector("_Frame",new Vector4(r.xMin,r.yMin,r.xMax,r.yMax)/1254f);
            paint.SetVector("_Deer",Vector4.zero);
            if(sleepMarks!=null) foreach(var mark in sleepMarks) mark.enabled=false;
        }

        public void Release()
        {
            foreach(var s in poses) Object.Destroy(s);
            if(sleepGlyph)
            {
                foreach(var mark in sleepMarks) Object.Destroy(mark.gameObject);
                Object.Destroy(sleepGlyph.texture);
                Object.Destroy(sleepGlyph);
            }
            Object.Destroy(paint);
        }
    }
}
