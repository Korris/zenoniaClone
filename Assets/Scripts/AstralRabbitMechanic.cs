using UnityEngine;

namespace ZenoniaProto
{
    // Hand-registered boot anchors for the front, profile and rear rows.
    sealed partial class AstralRabbitMechanic
    {
        readonly Sprite[] frames = new Sprite[21];
        readonly SpriteRenderer body;
        readonly Material material;
        readonly float ppu;
        float stride;
        // Left boot, right boot and (where applicable) grounded hammer x ranges.
        static readonly Vector4[] Soles = {
            new Vector4(223,261,358,403), new Vector4(665,704,798,836), new Vector4(1088,1131,1272,1307),
            new Vector4(211,256,347,397), new Vector4(661,701,803,853), new Vector4(1043,1088,1196,1251),
            new Vector4(202,251,369,412), new Vector4(646,690,785,826), new Vector4(1045,1088,1200,1253)
        };
        static readonly Vector4[] Floor = {
            new Vector4(0,315,0,0), new Vector4(0,315,0,0), new Vector4(0,315,1230,1350),
            new Vector4(0,639,0,0), new Vector4(0,638,0,0), new Vector4(0,638,1335,1407),
            new Vector4(0,978,0,0), new Vector4(0,978,0,0), new Vector4(0,978,1332,1397)
        };

        public static AstralRabbitMechanic Create(SpriteRenderer body, float ppu)
        {
            var walk = Resources.Load<Texture2D>("Sprites/astral-kin/mechanic-rabbit-stride");
            var attack = Resources.Load<Texture2D>("Sprites/astral-kin/mechanic-rabbit-smash");
            var shader = Resources.Load<Shader>("Shaders/AstralRabbit");
            if (!(walk && attack && shader && shader.isSupported)) return null;
            var m = new AstralRabbitMechanic(body, ppu, walk, attack, shader);
            // Cozy Storybook V4.0 repaints (Tools/build-mechanic-r4-sheets.py), same atlas layout: Delete / --v4-idle swaps them in (24/12/2026)
            m.walkR4 = Resources.Load<Texture2D>("Sprites/astral-kin/mechanic-rabbit-stride-r4");
            m.attackR4 = Resources.Load<Texture2D>("Sprites/astral-kin/mechanic-rabbit-smash-r4");
            m.walkR5 = Resources.Load<Texture2D>("Sprites/astral-kin/mechanic-rabbit-stride-r5"); // R5 = R4 with a slightly darker / thicker outline (Insert)
            m.walkOld = walk; m.attackOld = attack;
            return m;
        }

        Texture2D walkOld, attackOld, walkR4, attackR4, walkR5;
        bool usingR4, usingR5;
        /// <summary>True while the R4 sheets are drawn (AstralKinDemo then skips the V4 idle still overlay for the rabbit).</summary>
        public bool UsingR4 => usingR4;

        /// <summary>Rebuilds frames 0-17 from the old or the R4 sheets when the Delete test flag changes; R4 art paints its own outline (no ink).</summary>
        void PickSheets()
        {
            bool want = MechanicV4IdleTest.On && (walkR4 || attackR4);
            bool r5 = want && MechanicV4IdleTest.R5 && walkR5;
            if (want == usingR4 && r5 == usingR5) return;
            usingR4 = want; usingR5 = r5;
            for (int i = 0; i < 18; i++) if (frames[i]) Object.Destroy(frames[i]);
            BuildFrames(r5 ? walkR5 : want && walkR4 ? walkR4 : walkOld, want && attackR4 ? attackR4 : attackOld);
            material.SetFloat("_InkMute", want ? 1f : 0f);
            body.sprite = null;
        }

        /// <summary>Shows the idle-down frame with the rabbit's own material (ink outline included), for a figure that stands still
        /// beside the hero (AstralKinBuddy, `--astral-buddy`): same set-up the hero gets for frame 0 in its update.</summary>
        public void ShowStill()
        {
            Sprite art = frames[0];
            body.sprite = art;
            Rect r = art.rect;
            float w = art.texture.width, h = art.texture.height;
            material.SetVector("_Frame", new Vector4(r.xMin/w,r.yMin/h,r.xMax/w,r.yMax/h));
            material.SetVector("_Pose", new Vector4(0,1,0,0));
            material.SetVector("_Boots", Vector4.zero);
            material.SetVector("_Core", Vector4.zero);
            material.SetVector("_InkPad", new Vector4(0,0,400*art.pixelsPerUnit/(ppu*h),.5f));
            material.SetVector("_ArcArm", new Vector4(0,1,0,0));
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = Vector3.one;
        }

        AstralRabbitMechanic(SpriteRenderer body, float ppu, Texture2D walk, Texture2D attack, Shader shader)
        {
            this.body = body;
            this.ppu = ppu;
            material = new Material(shader);
            body.sharedMaterial = material;
            BuildFrames(walk, attack);
            var toss = Resources.Load<Texture2D>(TripleGearMine.ArtRoot+"throw");
            if (toss)
            {
                float sx = toss.width/2172f;
                for (int row=0;row<3;row++)
                {
                    float anchor = row == 0 ? 348 : row == 1 ? 322 : 378;
                    frames[18+row] = Sprite.Create(toss,new Rect(row*724*sx,0,724*sx,toss.height),
                        new Vector2(anchor/724,23f/724),ppu*sx*1.58f,0,SpriteMeshType.FullRect);
                }
            }
        }

        /// <summary>Frames 0-17 (stride + smash poses) from the two atlases.</summary>
        void BuildFrames(Texture2D walk, Texture2D attack)
        {
            // Bounds from top left, pivot at ground, scale by head size rather than hammer height.
            void Pose(int i, int x, int y, int w, int h, int footX, int footY, float size)
            {
                Texture2D sheet = i < 9 ? walk : attack;
                float k = sheet.width / (i < 9 ? 1254f : 1536f);
                Rect r = new Rect(x*k, sheet.height-(y+h)*k, w*k, h*k);
                frames[i] = Sprite.Create(sheet, r, new Vector2((footX-x)/(float)w,1f-(footY-y)/(float)h),
                    ppu*k/size,0,SpriteMeshType.FullRect);
            }
            Pose(0,95,0,320,398,233,383,1.16f);
            Pose(1,490,0,310,398,618,382,1.16f);
            Pose(2,891,0,320,398,1028,382,1.16f);
            Pose(3,102,403,285,395,225,785,1.18f);
            Pose(4,490,403,300,395,614,784,1.18f);
            Pose(5,895,403,284,395,1017,783,1.18f);
            Pose(6,48,804,315,423,234,1205,1.13f);
            Pose(7,440,804,300,423,624,1205,1.13f);
            Pose(8,842,804,315,423,1026,1205,1.13f);
            Pose(9,110,50,340,284,311,325,1.45f);
            Pose(10,625,0,250,334,750,325,1.45f);
            Pose(11,1040,53,338,305,1198,325,1.45f);
            Pose(12,60,382,380,280,301,649,1.49f);
            Pose(13,620,336,268,326,752,648,1.49f);
            Pose(14,1012,391,430,274,1130,647,1.49f);
            Pose(15,70,708,380,300,303,988,1.44f);
            Pose(16,610,659,265,349,738,989,1.44f);
            Pose(17,1010,721,410,287,1153,989,1.44f);
        }

        // Brass cog centres on idle / windup / lift / slam frames (top-left atlas pixels).
        static readonly Vector2[] Core = {
            new Vector2(333,173), new Vector2(305,591), new Vector2(134,984),
            new Vector2(178,162), new Vector2(709,35), new Vector2(1290,313),
            new Vector2(126,466), new Vector2(704,370), new Vector2(1372,604),
            new Vector2(138,825), new Vector2(751,690), new Vector2(1361,941)
        };

        public void Draw(HeroController hero, bool moving)
        {
            PickSheets();
            var cast = hero.HammerCast;
            bool toss = !cast && frames[18] && hero.MineThrowUntil > Time.time && !hero.IsBasicAttacking;
            int dir = cast ? cast.Facing : toss ? hero.MineThrowDirection : hero.Facing;
            int index = dir == 0 ? 0 : dir == 1 ? 6 : 3;
            float lift = 0, breath = 1;
            if (cast)
            {
                if (cast.Pose >= 0) index += 9 + cast.Pose;
                Vector2 cog = Core[index < 9 ? index/3 : index-6];
                material.SetVector("_Core",new Vector4(cog.x,cog.y,index < 9 ? 0 : 1,cast.Charge));
            }
            else if (toss) index = 18+index/3;
            else if (hero.IsBasicAttacking)
            {
                float t = hero.BasicAttackProgress;
                if (t < .86f) index += t < .22f ? 9 : t < .45f ? 10 : 11;
            }
            else if (moving)
            {
                stride = Mathf.Repeat(stride + Time.deltaTime / .56f, 1);
                int phase = (int)(stride * 4);
                index += phase == 0 ? 1 : phase == 2 ? 2 : 0;
                lift = Mathf.Abs(Mathf.Sin(stride * 2 * Mathf.PI)) * .65f;
            }
            else
            {
                stride = 0;
                breath += .009f * Mathf.Sin(Time.time * 3.6f);
            }
            Sprite art = frames[index];
            var dash=hero.RocketPose;
            bool boosting=!cast && dash!=null && dash.Pose && !hero.IsBasicAttacking;
            if(boosting)
            {
                art=dash.Pose;
                dir=dash.Facing;
                index=0;
                breath=1;
                lift=dash.Lift;
            }
            else if (!cast && hero.ClockPose && hero.ClockPoseUntil > Time.time && !hero.IsBasicAttacking)
            {
                art = hero.ClockPose;
                dir = hero.ClockFacing;
                index = 0;
                breath = 1;
                lift = 0;
            }
            bool resting = art == frames[0] && !moving && !cast && !toss && !hero.IsBasicAttacking
                && !hero.IsCasting && !hero.IsDead && hero.Riding == null && hero.FortuneJump == 0;
            if (!cast) material.SetVector("_Core",Vector4.zero);
            DrawIdle(resting,ref breath,ref lift);
            if (body.sprite != art)
            {
                body.sprite = art;
                Rect r = art.rect;
                float w = art.texture.width, h = art.texture.height;
                material.SetVector("_Frame", new Vector4(r.xMin/w,r.yMin/h,r.xMax/w,r.yMax/h));
                Vector4 floor = index < 9 || toss ? new Vector4(index == 6 ? 1 : 0,1,0,0) :
                    Vector4.Scale(Floor[index-9],new Vector4(1,1f/1024,1f/1536,1f/1536));
                material.SetVector("_Pose", floor);
                material.SetVector("_Boots", index < 9 || toss ? Vector4.zero : Soles[index-9]/1536f);
                material.SetVector("_InkPad", new Vector4(0,0,400*art.pixelsPerUnit/(ppu*h),.5f));
            }
            body.transform.localPosition = new Vector3(SmashRetreat(hero,dir,cast),lift+hero.FortuneJump,0);
            body.transform.localScale = new Vector3(dir == 2 ? -1 : 1,breath,1) * (boosting || art == hero.ClockPose ? 448f/ppu : 1f);
            if(boosting) dash.Attach(body.transform,art);
            float drive=art==hero.ClockPose ? hero.ArcDrive : 0;
            float rad=drive*.91f;
            float cs=Mathf.Cos(rad), sn=Mathf.Sin(rad);
            material.SetVector("_ArcArm",new Vector4(drive,cs,sn,0));
            if (art == hero.ClockPose)
            {
                Vector2 lens = Vector2.Scale(art.rect.size,new Vector2(.8f,.82f));
                if(drive>0)
                {
                    // Same shoulder pivot and torso lean as AstralRabbit.shader.
                    Vector2 px=new Vector2(191+99*cs+125*sn,204+99*sn-125*cs);
                    px.x+=drive*(425-px.y)*.13f;
                    px.y+=drive*(425-px.y)*.087f;
                    lens=Vector2.Scale(art.rect.size,new Vector2(px.x/362,1-px.y/440));
                }
                hero.ClockLens=body.transform.TransformPoint((lens-art.pivot)/art.pixelsPerUnit);
            }
            if (cast && cast.Pose == 2)
            {
                // Bottom centre of the striking face in the 1536 x 1024 smash atlas.
                // Transform only after applying this pose's pivot, scale and left mirror.
                Vector2 contact = dir == 0 ? new Vector2(1290,342) :
                    dir == 1 ? new Vector2(1364,981) : new Vector2(1372,652);
                Vector2 pixel = new Vector2(contact.x,1024f-contact.y) * (art.texture.width/1536f);
                Vector2 local = (pixel - art.rect.min - art.pivot) / art.pixelsPerUnit;
                cast.AnchorImpact(body.transform.TransformPoint(local));
            }
        }

        /// <summary>
        /// Side basic attack: the slam pose reaches the striking face ~242 atlas px ahead of the feet, far past the lock reach (12 + 4 units
        /// from the chest), so the rabbit looked glued to the monster (user 22/12/2026, same complaint as the Warrior: fixed there in
        /// AstralKinWalkFigure.LionCut.cs). Like the lion, the figure steps back (root-space x, figure only, gameplay unchanged) so the
        /// hammer face lands just inside the locked monster's body edge; eased in over the wind-up, out after the slam.
        /// </summary>
        float SmashRetreat(HeroController hero, int dir, GearbreakerFx cast)
        {
            if (cast || dir < 2 || !hero.IsBasicAttacking || hero.LockTarget == null) return 0f;
            Sprite slam = frames[14]; // side slam pose; its feet pivot is (1130, 647), the striking face (1372, 652) in the 1536 atlas
            float k = slam.texture.width / 1536f;
            float scale = Mathf.Max(.01f, body.transform.parent.lossyScale.x);
            float reach = (1372f - 1130f) * k / slam.pixelsPerUnit * scale; // world units, feet -> hammer face
            Vector2 chest = hero.ChestPoint;
            float gap = Mathf.Abs(HeroController.ContactPoint(hero.LockTarget, chest).x - chest.x);
            float back = Mathf.Max(0f, reach - gap - 3f) / scale; // 3 units = the face sinks a little into the body
            float t = hero.BasicAttackProgress;
            float ease = Mathf.SmoothStep(0, 1, t / .22f) - Mathf.SmoothStep(0, 1, (t - .86f) / .14f);
            return (dir == 2 ? 1f : -1f) * back * ease;
        }

        public void Release()
        {
            foreach (Sprite frame in frames) Object.Destroy(frame);
            if (toy) Object.Destroy(toy.gameObject);
            if (toyPaint) Object.Destroy(toyPaint);
            Object.Destroy(material);
        }
    }
}
