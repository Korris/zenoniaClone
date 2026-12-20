using UnityEngine;

namespace ZenoniaProto
{
    // Read the displayed saddle frame without changing the human rider or its timing.
    public partial class HeroRenderer
    {
        internal bool IsAnimalMountPart(Renderer r)
        {
            return r == mountBack || r == mountFront || r == mountShadow ||
                r.name.StartsWith("MountAura", System.StringComparison.Ordinal);
        }

        internal bool AnimalSeat(MountSet set, out int row, out Vector2 seat)
        {
            row = 0;
            seat = default;
            if (!riding || set == null || !mountRoot || ForceScreenRow < 0) return false;
            row = Rpg.MountRules.SheetRow(ForceScreenRow);
            for (int i = 0; i < set.Frames(row); i++)
            {
                // A full front view can have no back piece, and vice versa.
                if (set.Back[row][i] != mountBack.sprite || set.Front[row][i] != mountFront.sprite) continue;
                seat = mountRoot.TransformPoint(set.Seat(row, i));
                return true;
            }
            return false;
        }
    }

    public sealed partial class AstralKinWalkFigure
    {
        readonly Sprite[] seated = new Sprite[4];
        const float RideScale = .47f;

        bool DrawSeated(int row, Vector2 worldSeat, int order)
        {
            if (!seated[0])
            {
                var art = Resources.Load<Texture2D>("Sprites/astral-kin/ride/warrior-seated");
                if (!art) return false;
                // Collar and saddle coordinates in the 1254 px source, measured from top left.
                Sprite Cell(int x, int y, int sx, int sy)
                {
                    float k = art.width / 1254f;
                    return Sprite.Create(art, new Rect(x*k, (627-y)*k, 627*k, 627*k),
                        new Vector2((sx-x)/627f, 1-(sy-y)/627f), ppu*k/RideScale, 0, SpriteMeshType.FullRect);
                }
                seated[0] = Cell(0,0,328,414);
                seated[1] = Cell(627,0,938,414);
                seated[2] = seated[3] = Cell(627,627,925,1037);
                Debug.Log("[Astral] Animal rider ready");
            }
            if (wasIdleMats) { RestoreIdleMaterials(); wasIdleMats = false; }
            wasIdle = false;
            attackBody.enabled = legs.enabled = false;
            if (sword) sword.enabled = false;
            if (hand) hand.enabled = false;
            if (idleFront) idleFront.enabled = false;

            Vector3 anchor = body.transform.parent.InverseTransformPoint(worldSeat);
            anchor.z = 0;
            float side = row == 2 ? -1 : row == 3 ? 1 : 0;
            Vector3 neck = new Vector3(-side*6, row < 2 ? 268 : 266, 0);
            Vector3 hip = new Vector3(-side*64, 50, 0);
            void LayerAt(SpriteRenderer sr, Sprite art, Vector3 offset, int layer)
            {
                sr.enabled = art != null;
                sr.sprite = art;
                sr.sortingOrder = order + layer;
                sr.transform.localScale = Vector3.one;
                sr.transform.localRotation = Quaternion.identity;
                sr.transform.localPosition = anchor + offset * (RideScale / ppu);
            }
            body.flipX = row == 2;
            LayerAt(body, seated[row], Vector3.zero, 4);
            LayerAt(head, Display(heads[row]), neck, 7);
            LayerAt(tail, Display(tails[row]), hip, tailFront[row] ? 8 : 2);
            tail.transform.localRotation = Quaternion.Euler(0,0,TailSwayDeg*Mathf.Sin(Time.time*TailSwayHz*2*Mathf.PI));
            return true;
        }
    }
}
