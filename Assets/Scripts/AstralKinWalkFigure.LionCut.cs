using UnityEngine;

namespace ZenoniaProto
{
    public sealed partial class AstralKinWalkFigure
    {
        struct CutPose
        {
            internal Sprite body, glove;
            internal Vector3 wrist;
        }
        CutPose[][] lionCut;

        void ReleaseLionCut()
        {
            if (lionCut == null) return;
            foreach (var row in lionCut)
                if (row != null) foreach (var pose in row)
                {
                    Object.Destroy(pose.body);
                    Object.Destroy(pose.glove);
                }
            lionCut = null;
        }

        void LoadLionCut()
        {
            lionCut = new CutPose[3][];
            const string root = "Sprites/astral-kin/attack/lion-bound-";
            var side = Resources.Load<Texture2D>(root+"side");
            var vertical = Resources.Load<Texture2D>(root+"vertical");
            // Coordinates in each full sheet, measured from top left. The ground
            // stays below the trailing foot during flight. Mirror around this root.
            CutPose Cell(Texture2D t,int left,int top,int right,int bottom,int rootX,int ground,int x,int y,float height)
            {
                float density = ppu*height/400f;
                var bounds = new Rect(left,t.height-bottom,right-left,bottom-top);
                var pivot = new Vector2((rootX-left)/bounds.width,(bottom-ground)/bounds.height);
                return new CutPose {
                    body = Sprite.Create(t,bounds,pivot,density,0,SpriteMeshType.FullRect),
                    glove = Sprite.Create(t,new Rect(x-15,t.height-y-15,30,30),Vector2.one*.5f,density,0,SpriteMeshType.FullRect),
                    wrist = new Vector3(x-rootX,ground-y,0)/density
                };
            }
            if (side) lionCut[2] = new[] {
                Cell(side,0,0,402,495,207,477,228,435,395),
                Cell(side,402,0,760,495,600,477,581,193,395),
                Cell(side,760,0,1160,495,992,475,992,80,395),
                Cell(side,1160,0,1606,495,1400,477,1563,136,395),
                Cell(side,0,510,435,979,213,934,402,774,395),
                Cell(side,435,510,812,979,603,931,765,892,395),
                Cell(side,812,510,1200,979,1015,933,1063,867,395),
                Cell(side,1200,510,1606,979,1427,934,1399,788,395)
            };
            if (!vertical) return;
            lionCut[0] = new[] {
                Cell(vertical,0,0,425,443,219,431,197,410,434),
                Cell(vertical,425,0,876,443,656,432,565,80,434),
                Cell(vertical,876,0,1312,443,1105,432,1084,292,434),
                Cell(vertical,1312,0,1774,443,1550,431,1578,412,434)
            };
            lionCut[1] = new[] {
                Cell(vertical,0,443,425,887,220,860,354,818,434),
                Cell(vertical,425,443,876,887,651,856,753,503,434),
                Cell(vertical,876,443,1312,887,1090,866,1249,656,434),
                Cell(vertical,1312,443,1774,887,1550,864,1664,841,434)
            };
        }

        bool DrawLionCut(HeroController me,int v,int d,float p,int order)
        {
            if (lionCut == null) LoadLionCut();
            var poses = lionCut[Mathf.Min(d,2)];
            if (poses == null) return false;
            bool side = d>=2;
            float sign = d==2 ? -1 : 1;
            // Lead with the knee. Cross the contact pose at the existing 30% hit,
            // letting the cape continue past the landing before standing again.
            int frame = side ? (p<.08f ? 0 : p<.155f ? 1 : p<.23f ? 2 : p<.30f ? 3 :
                p<.42f ? 4 : p<.61f ? 5 : p<.80f ? 6 : 7)
                : (p<.10f ? 0 : p<.30f ? 1 : p<.43f ? 2 : p<.68f ? 3 : p<.82f ? 0 : 2);
            var pose = poses[frame];
            // The pose already extends the wrist by about half a body. Keep
            // the root planted and reserve space between the glove and target.
            float drive = 0f;
            if (me.LockTarget != null && side)
            {
                Vector2 chest = me.ChestPoint;
                float gap = Vector2.Distance(chest,HeroController.ContactPoint(me.LockTarget,chest));
                float retreat = Mathf.Clamp(poses[4].wrist.x + 3f - gap,0f,3f);
                drive = -retreat*(EaseRange(p,0,.23f)-EaseRange(p,.59f,.92f));
            }
            float lift = (side ? .35f : 1.7f)*(EaseRange(p,.09f,.18f)-EaseRange(p,.18f,.30f));
            Vector3 shift = Quaternion.Euler(0,0,v*45f)*Vector3.down*drive + Vector3.up*lift;
            body.enabled = head.enabled = tail.enabled = legs.enabled = false;
            attackBody.enabled = true;
            attackBody.sprite = pose.body;
            attackBody.sortingOrder = order+4;
            attackBody.transform.localPosition = shift;
            attackBody.transform.localRotation = Quaternion.identity;
            attackBody.transform.localScale = new Vector3(sign,1,1);
            sword.enabled = true;
            sword.transform.localPosition = shift+new Vector3(sign*pose.wrist.x,pose.wrist.y,0);
            sword.sortingOrder = order+(d==1 ? 3 : 5);
            hand.sprite = pose.glove;
            hand.enabled = true;
            hand.sortingOrder = order+6;
            hand.transform.localPosition = sword.transform.localPosition;
            hand.transform.localScale = attackBody.transform.localScale;
            hand.transform.localRotation = Quaternion.identity;
            float pitch = v==1 || v==7 ? 16 : v==3 || v==5 ? -20 : 0;
            if (side && pitch == 0 && me.LockTarget != null)
            {
                Vector2 aim = me.LockTarget.Center - me.Position;
                float drop = poses[4].wrist.y - aim.y;
                pitch = Mathf.Clamp(Mathf.Atan2(drop,Mathf.Max(6f,Mathf.Abs(aim.x)-poses[4].wrist.x))*Mathf.Rad2Deg,-12f,27f);
            }
            float ready = side ? sign*121 : d==0 ? -122 : 119;
            float load = side ? -48*sign : d==0 ? -45 : 48;
            float contact = side ? sign*(89+pitch) : d==0 ? -159 : 10;
            float finish = side ? sign*(108+pitch) : d==0 ? -255 : 52;
            float angle = Mathf.Lerp(side ? sign*96 : d==0 ? -99 : 95,load,EaseRange(p,.035f,.16f));
            angle = Mathf.Lerp(angle,contact,EaseRange(p,.19f,.30f));
            angle = Mathf.Lerp(angle,finish,EaseRange(p,.30f,.48f));
            angle = Mathf.Lerp(angle,ready,EaseRange(p,.62f,.98f));
            float fold = EaseRange(p,.03f,.08f)-EaseRange(p,.09f,.16f);
            float depth = EaseRange(p,.24f,.32f)-EaseRange(p,.38f,.49f);
            float reach = 1f-.35f*fold-(side ? 0 : .48f)*depth;
            sword.transform.localScale=Vector3.Scale(sword.transform.localScale,new Vector3(1,reach,1));
            sword.transform.localRotation=Quaternion.Euler(0,0,-angle);
            cutView = -1;
            return true;
        }
    }
}
