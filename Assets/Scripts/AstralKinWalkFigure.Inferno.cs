using UnityEngine;

namespace ZenoniaProto
{
    public sealed partial class AstralKinWalkFigure
    {
        CutPose[] inferno;
        // Clockwise degrees from up, unwrapped so the cut travels through the
        // foreground, behind the cape, and out to the leading side only once.
        // Skip the atlas's last, differently proportioned stance. Recover on
        // the normal idle skeleton, continuing the blade arc from the last cut.
        const float InfernoRest = 2.08f;
        const float RestBlade = 101f;
        static readonly float[] InfernoPhase = {0,.14f,.44f,.75f,1,1.19f,1.34f,1.48f,1.60f,1.74f,1.88f,InfernoRest};
        static readonly float[] InfernoAngle = {-111,-119,-111,-42,174,204,252,273,295,421,451,360+RestBlade};

        void LoadInferno()
        {
            var sheet = Resources.Load<Texture2D>("Sprites/astral-kin/attack/lion-inferno");
            if (!sheet) return;
            inferno = new CutPose[InfernoPhase.Length-1];
            // Root and grip in sheet pixels, top-left origin. Airborne feet
            // are projected onto the same vertical axis as the ground shadow.
            void Pose(int i,int cx,int floor,int gx,int gy)
            {
                int l = i%4*362+6, top = i/4==0 ? 3 : i/4==1 ? 366 : 724;
                int bottom = i/4==0 ? 355 : i/4==1 ? 705 : 1074;
                var rect = new Rect(l,sheet.height-bottom,350,bottom-top);
                float density = ppu*310f/400f;
                var origin = new Vector2((cx-l)/rect.width,(bottom-floor)/rect.height);
                inferno[i].body = Sprite.Create(sheet,rect,origin,density,0,SpriteMeshType.FullRect);
                inferno[i].glove = Sprite.Create(sheet,new Rect(gx-11,sheet.height-gy-11,22,22),
                    Vector2.one*.5f,density,0,SpriteMeshType.FullRect);
                inferno[i].wrist = new Vector3(gx-cx,floor-gy,0)/density;
            }
            Pose(0,193,353,221,342); Pose(1,554,334,505,211);
            Pose(2,914,324,873,201); Pose(3,1278,334,1304,93);
            Pose(4,193,692,205,675); Pose(5,553,692,518,595);
            Pose(6,916,692,797,542); Pose(7,1254,692,1140,545);
            Pose(8,159,1054,56,891); Pose(9,529,1054,647,886);
            Pose(10,917,1054,1040,905);
        }

        void ReleaseInferno()
        {
            if (inferno == null) return;
            foreach (var pose in inferno) { Object.Destroy(pose.body); Object.Destroy(pose.glove); }
            inferno = null;
        }

        bool DrawInferno(InfernoCrashUltimate cast,int order)
        {
            if (cast.Motion >= InfernoRest) return false;
            if (inferno == null) LoadInferno();
            if (inferno == null) return false;
            if (wasIdleMats) { RestoreIdleMaterials(); wasIdleMats = false; }
            wasIdle = false;
            if (idleFront != null) idleFront.enabled = false;
            body.enabled = head.enabled = legs.enabled = tail.enabled = false;
            cutView = -1;
            float t = cast.Motion, sign = cast.Side;
            int i = 0;
            while (i+1 < inferno.Length && t >= InfernoPhase[i+1]) i++;
            var pose = inferno[i];
            float u = EaseRange(t,InfernoPhase[i],InfernoPhase[i+1]);
            float angle = Mathf.Lerp(InfernoAngle[i],InfernoAngle[i+1],u);
            float height = cast.Lift / Mathf.Max(.01f,attackBody.transform.parent.lossyScale.y);
            Vector3 lift = Vector3.up*height;
            Vector3 mirror = new Vector3(sign,1,1);
            attackBody.enabled = true;
            attackBody.sprite = pose.body;
            attackBody.sortingOrder = order+4;
            attackBody.transform.localScale = mirror;
            attackBody.transform.localPosition = lift;
            attackBody.transform.localRotation = Quaternion.identity;
            bool behind = i==8 || i==9;
            sword.enabled = hand.enabled = true;
            sword.sortingOrder = order+(behind ? 3 : 5);
            sword.transform.localPosition = lift + Vector3.Scale(pose.wrist,mirror);
            sword.transform.localRotation = Quaternion.Euler(0,0,-sign*angle);
            // Foreshorten the blade through the ground strike and edge-on spin.
            float length = 1f - .30f*(EaseRange(t,.92f,1f)-EaseRange(t,1.08f,1.26f))
                - .60f*(EaseRange(t,1.60f,1.68f)-EaseRange(t,1.68f,1.77f));
            sword.transform.localScale = Vector3.Scale(sword.transform.localScale,new Vector3(1,length,1));
            hand.sprite = pose.glove;
            hand.sortingOrder = order+6;
            hand.transform.localPosition = sword.transform.localPosition;
            hand.transform.localScale = mirror;
            hand.transform.localRotation = Quaternion.identity;
            return true;
        }
    }
}
