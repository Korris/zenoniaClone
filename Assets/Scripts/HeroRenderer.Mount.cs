using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Riding (HeroController.Mount.cs). The mount is drawn under the hero's root (not the lean, which carries the rider). The rider is the class's
    /// SEATED body (painted anim "ride" of the layered set, legs bent astride, Tools/build-mount-rider-seated.py; user 05/12: "làm sprite ngồi cong chân
    /// trên pet chứ") with the usual head / hair / collar layers on the idle neck anchors, lifted so its crotch (Data/mounts/riders/&lt;class&gt;.json)
    /// sits on the mount's seat. Weapons are hidden while riding.
    /// Order (stride 16): mount back = base - 1 (behind every hero layer). Mount front (the part below its cut row) = base + 13 over the rider when
    /// seen from the front / back (the head and chest of the mount are nearer than the rider's lap), base - 1 behind it from the side (the near leg
    /// hangs over the flank; the far leg is hidden behind the near one in the seated art).
    /// </summary>
    public partial class HeroRenderer
    {
        const int MountBackOrder = -1, MountFrontOrder = 13;

        [System.Serializable] class RiderJson { public int cellW = 406, cellH = 510, feetY = 498; public SeatRow[] seats; }
        [System.Serializable] class SeatRow { public int x, y; }

        SpriteRenderer mountBack, mountFront, mountShadow;
        Transform mountRoot;
        bool riding;
        Vector2[] riderSeat;          // per Dir8 row, local units from the feet (before the figure scale); null = this class has no seated art
        bool riderSeatRead;

        /// <summary>Weapon / offhand layers hidden (riding).</summary>
        public bool HideHeldGear { get; set; }
        /// <summary>Only the weapon hidden (not the offhand, wings or hover) while a skill flies it (Blade Cyclone V2: the greatsword orbits the hero).</summary>
        public bool SkillHidesWeapon { get; set; }
        /// <summary>Art tier of the held weapon (class.json weapons[].item: greatsword t0-t9) for skill FX that draw the weapon itself.</summary>
        public int WeaponArt { get { return weaponArt; } }
        /// <summary>World units per pixel of the held weapon art (0 without a layered set): a skill flying the weapon draws it this size (Blade Cyclone).</summary>
        public float WeaponWorldPerPixel { get { return layered != null ? layered.WeaponWorldPerPixel : 0f; } }
        /// <summary>World centre of the held weapon as drawn this frame (null: none shown / no layered set).</summary>
        public Vector3? WeaponCenter { get { return layered != null ? layered.WeaponCenter : null; } }
        /// <summary>&gt;= 0: the screen Dir8 row every layered / soft part draws, whatever the facing (riding: the mount's cardinal). -1 = normal.</summary>
        public int ForceScreenRow { get; set; } = -1;

        /// <summary>True when this hero has a seated body to ride with (layered set with a "ride" anim + its seat file).</summary>
        public bool CanRide { get { return RiderSeats() != null; } }

        Vector2[] RiderSeats()
        {
            if (riderSeatRead) return riderSeat;
            riderSeatRead = true;
            if (layered == null || !layered.Set.HasAnim("ride")) return null;
            TextAsset ta = Resources.Load<TextAsset>("Data/mounts/riders/" + cls.Name.ToLowerInvariant());
            if (ta == null) return null;
            RiderJson f = JsonUtility.FromJson<RiderJson>(ta.text);
            if (f == null || f.seats == null || f.seats.Length < 8) return null;
            float ppu = layered.Set.Ppu;
            riderSeat = new Vector2[8];
            for (int d = 0; d < 8; d++) riderSeat[d] = new Vector2((f.seats[d].x - f.cellW * 0.5f) / ppu, (f.feetY - f.seats[d].y) / ppu);
            return riderSeat;
        }

        void EnsureMountParts()
        {
            if (mountRoot != null) return;
            mountRoot = new GameObject("Mount").transform;
            mountRoot.SetParent(transform, false);
            mountBack = ProceduralSprites.Child(mountRoot, "MountBack", null);
            mountFront = ProceduralSprites.Child(mountRoot, "MountFront", null);
            // The mount's own ground blob (the hero's is hidden while riding: its lifted lean would read as hovering and fade it, GroundShadowBlobs)
            mountShadow = ProceduralSprites.Child(transform, "MountShadow", ProceduralSprites.Shadow());
            mountShadow.color = new Color(1f, 1f, 1f, 0f);
            GroundShadowBlobs.Attach(mountShadow, ShadowKind.Hero);
        }

        /// <summary>
        /// Draws mount `set`, sheet row `row` (0 down, 1 up, 2 left, 3 right), frame `frame`, and puts the seated rider (already shown by Show("ride"))
        /// on its seat; riderDir8 = the Dir8 row the rider is drawn in. Call after Show / Lean each frame while riding.
        /// </summary>
        public void ShowMount(MountSet set, int row, int frame, int riderDir8, int orderBase, float alpha)
        {
            Vector2[] rs = RiderSeats();
            if (set == null || set.Frames(row) == 0 || rs == null) { HideMount(); return; }
            EnsureMountParts();
            frame = ((frame % set.Frames(row)) + set.Frames(row)) % set.Frames(row);
            float k = FigureK;
            mountRoot.localScale = new Vector3(k, k, 1f);
            var tint = new Color(1f, 1f, 1f, alpha);
            bool side = row >= 2;
            Place(mountBack, set.Back[row][frame], orderBase + MountBackOrder, tint);
            Place(mountFront, set.Front[row][frame], orderBase + (side ? MountBackOrder : MountFrontOrder), tint);
            float w = set.ShadowWidth(row) * k;
            mountShadow.transform.localScale = new Vector3(w, w, 1f);
            mountShadow.sortingOrder = orderBase;
            mountShadow.color = new Color(1f, 1f, 1f, 0.3f * alpha);
            shadow.color = new Color(1f, 1f, 1f, 0f);
            Vector2 seat = set.Seat(row, frame) * k, crotch = rs[Mathf.Clamp(riderDir8, 0, 7)] * k;
            Lift(seat.y - crotch.y, seat.x - crotch.x);
            lean.localRotation = Quaternion.identity; // the rider sits upright (no walking lean)
            riding = true;
        }

        public void HideMount()
        {
            if (!riding) return;
            riding = false;
            HideAuraBolts();
            if (mountBack != null) { mountBack.sprite = null; mountFront.sprite = null; mountShadow.color = new Color(1f, 1f, 1f, 0f); }
            Lift(0f);
        }

        static void Place(SpriteRenderer r, Sprite s, int order, Color tint)
        {
            r.sprite = s;
            r.sortingOrder = order;
            r.color = tint;
        }
    }
}
