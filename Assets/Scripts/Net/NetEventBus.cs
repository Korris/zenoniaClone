using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Server side collector of gameplay events (attack swings, bolts, hits, deaths, level-ups ...). Gameplay code calls the typed Emit helpers
    /// at the moment something visible happens; they cost one branch when no server runs (offline / client). Events are kept per zone; ZoneServer drains
    /// each zone once per tick and routes each item: zone-wide, owner only, or to every client whose area of interest contains the event position.
    /// </summary>
    public static class NetEventBus
    {
        public struct Queued { public NetEvent Ev; public Vector2 At; public ushort OwnerHero; public bool ZoneWide; }

        /// <summary>True while a ZoneServer runs in this process (server / host).</summary>
        public static bool Active;
        static readonly List<Queued> NoZoneEvents = new List<Queued>();
        /// <summary>This tick's events of the zone the running code belongs to: heroes in other zones can never receive them.</summary>
        public static List<Queued> Pending { get { return Zone.Main != null ? Zone.Main.Events : NoZoneEvents; } }
        static ushort boltSeq;

        public static void ResetState() { Active = false; Pending.Clear(); boltSeq = 0; }

        static void Add(NetEvent e, Vector2 at, ushort owner = 0, bool zoneWide = false)
        {
            Pending.Add(new Queued { Ev = e, At = at, OwnerHero = owner, ZoneWide = zoneWide });
        }

        static ushort Clamp16(float v) { return (ushort)Mathf.Clamp(Mathf.RoundToInt(v), 0, 65535); }
        static sbyte Knock(float v) { return (sbyte)Mathf.Clamp(Mathf.RoundToInt(v * 0.5f), -127, 127); }

        /// <summary>A combo step started hitting (melee swing FX); echo = the second stab of a double stab.</summary>
        public static void AttackStep(HeroController h, int step, bool echo)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.AttackStep, Id = h.NetId, Step = (byte)(step | (echo ? 0x80 : 0)), Facing = (byte)h.Facing }, h.Position);
        }

        /// <summary>A ranged shot left the hero; returns the bolt id the matching BoltEnd carries (0 when no server).</summary>
        public static ushort BoltFired(HeroController h, int step, Vector2 pos, float angleDeg, bool finisher)
        {
            if (!Active) return 0;
            if (++boltSeq == 0) boltSeq = 1;
            Add(new NetEvent
            {
                Type = NetEventType.BoltFired, Id = boltSeq, Other = h.NetId, Step = (byte)step, X = NetQuantize.Pos(pos.x), Y = NetQuantize.Pos(pos.y),
                Angle = NetQuantize.Angle(angleDeg), Flags = (byte)(finisher ? 1 : 0),
            }, pos);
            return boltSeq;
        }

        /// <summary>A bolt ended: Flags bit0 = burst, bit1 = expired in the air (no impact picture).</summary>
        public static void BoltEnd(ushort id, Vector2 at, bool exploded, bool expired = false)
        {
            if (!Active || id == 0) return;
            Add(new NetEvent { Type = NetEventType.BoltEnd, Id = id, X = NetQuantize.Pos(at.x), Y = NetQuantize.Pos(at.y), Flags = (byte)((exploded ? 1 : 0) | (expired ? 2 : 0)) }, at);
        }

        public static void MonsterHit(Monster m, HeroController src, int dmg, Vector2 knock, bool crit, bool finisher, bool quiet, int petKind = 0)
        {
            if (!Active) return;
            byte flags = (byte)((crit ? HitFlags.Crit : 0) | (finisher ? HitFlags.Finisher : 0) | (quiet ? HitFlags.Quiet : 0) | (petKind == 1 ? HitFlags.Pet : 0) | (petKind == 2 ? HitFlags.PetSkill : 0));
            Add(new NetEvent
            {
                Type = NetEventType.MonsterHit, Id = m.NetId, Other = src != null ? src.NetId : (ushort)0, Dmg = Clamp16(dmg),
                HpLeft = Clamp16(Mathf.Ceil(Mathf.Max(0f, m.Hp))), Flags = flags, KnockX = Knock(knock.x), KnockY = Knock(knock.y),
            }, m.Feet);
        }

        public static void HeroHit(HeroController h, int dmg)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.HeroHit, Id = h.NetId, Dmg = Clamp16(dmg) }, h.Position);
        }

        /// <summary>Tree skill cast (see SkillCastCode): `salt` = the input step that pressed the key, shared by every side so rain drops land alike.</summary>
        public static void SkillCast(HeroController h, int index, int rank, int salt, Vector2? ground = null)
        {
            if (!Active) return;
            Vector2 at = h.Position;
            var e = new NetEvent
            {
                Type = NetEventType.SkillCast, Id = h.NetId, Step = SkillCastCode.Pack(index, rank), X = NetQuantize.Pos(at.x), Y = NetQuantize.Pos(at.y), Facing = (byte)h.Facing,
                Other = (ushort)(salt & 0xFFFF),
            };
            if (ground.HasValue) SkillCastCode.SetGround(ref e, ground.Value.x, ground.Value.y); // protocol 38: Ground skills carry the clamped centre
            Add(e, at);
        }

        /// <summary>A Deploy Turret fired at `foe`, whose centre is at `aim` now. Heard by whoever has the turret in its area of interest; the hit itself is a MonsterHit when the shot arrives.</summary>
        public static void TurretShot(DeployedTurret t, Monster foe, Vector2 aim)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.TurretShot, Id = t.NetId, Other = foe.NetId, X = NetQuantize.Pos(aim.x), Y = NetQuantize.Pos(aim.y) }, t.Feet);
        }

        /// <summary>A Pet Companion skill went off (HeroController.Pet.cs): viewers draw it (PetSkillFx); the damage / shield / heal reach them as usual (MonsterHit, SelfState).</summary>
        public static void PetSkill(HeroController owner, Monster target, Rpg.PetSkillKind kind, bool basic = false, bool support = false)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.PetSkill, Id = owner.NetId, Other = target != null ? target.NetId : (ushort)0, Step = (byte)((byte)kind | (basic ? 0x80 : 0) | (support ? 0x40 : 0)) }, owner.Position); // bit 7 = the 2 s basic attack, bit 6 = a support pet's skill
        }

        /// <summary>A fallen boss may be caught for `ms` (PetCaptureService): zone-wide, so whoever had a share sees the ball prompt.</summary>
        public static void PetCapturable(Monster m, bool wanted, uint ms)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.PetCapturable, Id = m.NetId, X = NetQuantize.Pos(m.Feet.x), Y = NetQuantize.Pos(m.Feet.y), Step = (byte)(wanted ? 1 : 0), Value = ms }, m.Feet, 0, true);
        }

        public static void HeroDied(HeroController h)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.HeroDied, Id = h.NetId, X = NetQuantize.Pos(h.Position.x), Y = NetQuantize.Pos(h.Position.y) }, h.Position);
        }

        /// <summary>A hero stands up: `reviver` null = it returned to town (Respawn), else an ally's Divine Ascension raised it where it lay (Other = the reviver's id; clients call ClericReviveFx).</summary>
        public static void HeroRespawned(HeroController h, HeroController reviver)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.HeroRespawned, Id = h.NetId, Other = reviver != null ? reviver.NetId : (ushort)0, X = NetQuantize.Pos(h.Position.x), Y = NetQuantize.Pos(h.Position.y) }, h.Position);
        }

        public static void ExpGain(HeroController h, int exp, int levels)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.ExpGain, Id = h.NetId, Value = (uint)Mathf.Max(0, exp), Step = (byte)Mathf.Clamp(levels, 0, 255) }, h.Position, h.NetId);
        }

        public static void LevelUp(HeroController h, int level)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.LevelUp, Id = h.NetId, Step = (byte)Mathf.Clamp(level, 0, 255) }, h.Position);
        }

        public static void Potion(HeroController h, bool hp, int size)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.PotionUsed, Id = h.NetId, Step = Rpg.PotionCatalog.PackEvent(hp, size) }, h.Position);
        }

        public static void Appearance(HeroController h)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.AppearanceChanged, Id = h.NetId, Look = AppearanceOf(h) }, h.Position);
        }

        public static void Toast(HeroController h, string text, Color color)
        {
            if (!Active || h == null) return;
            Color32 c = color;
            Add(new NetEvent { Type = NetEventType.Toast, Text = text, Value = ((uint)c.r << 24) | ((uint)c.g << 16) | ((uint)c.b << 8) | c.a }, h.Position, h.NetId);
        }

        /// <summary>A monster card dropped for this hero (owner only); `first` = new in the Album; `full` = 999 copies were held, it was sold for gold instead; `skipped` = ... and the Gold cap held the sale back, the copy was dropped.</summary>
        public static void CardDrop(HeroController h, int cardIndex, bool first, bool full = false, bool skipped = false)
        {
            if (!Active || h == null) return;
            Add(new NetEvent { Type = NetEventType.CardDrop, Step = (byte)cardIndex, Flags = (byte)((first ? 1 : 0) | (full ? 2 : 0) | (skipped ? 4 : 0)) }, h.Position, h.NetId);
        }

        /// <summary>One locked shape of a wanted boss skill's telegraph: `center` + `dirDeg` already resolved (origin / facing, or the first safe
        /// lane's centre), `atMs` the server-clock moment it strikes (same clock as ServerTimeMs / NetClient.ServerNowMs). A multi-circle skill
        /// (Crystal Fall, Poison Bloom ...) calls this once per locked circle.</summary>
        public static void WantedSkillTelegraph(Monster boss, int skillId, Vector2 center, float dirDeg, uint atMs)
        {
            if (!Active) return;
            Add(new NetEvent
            {
                Type = NetEventType.WantedSkillTelegraph, Id = boss.NetId, Step = (byte)skillId,
                X = NetQuantize.Pos(center.x), Y = NetQuantize.Pos(center.y), Angle = NetQuantize.Angle(dirDeg), Value = atMs,
            }, center, 0, true); // zone-wide: everyone must see the warning, not just whoever is already in the AOI grid near the boss
        }

        /// <summary>A wanted boss status on hero `h` changed (poison applied / refreshed: `msLeft` &gt; 0; cured or drained: 0). AOI around the hero:
        /// its own client (HUD icon), party members in sight (party bar) and everyone near (on-body effect).</summary>
        public static void HeroStatus(HeroController h, ZenoniaProto.Rpg.StatusKind kind, float msLeft, bool drained)
        {
            if (!Active || h == null) return;
            Add(new NetEvent { Type = NetEventType.HeroStatus, Id = h.NetId, Step = HeroStatusCode.Pack((int)kind, drained), Value = (uint)Mathf.Max(0f, msLeft) }, h.Position);
        }

        /// <summary>A timed buff landed on hero `h` (applied / refreshed by `caster`; `source` = BuffSource byte, `msLeft` = its time on the server).
        /// AOI around the hero, so every client that sees the hero can draw its status for the real time (ClericBuffStatusSource), not only
        /// the hero's own client (SelfState).</summary>
        public static void AllyBuff(HeroController h, HeroController caster, byte source, float msLeft)
        {
            if (!Active || h == null) return;
            Add(new NetEvent { Type = NetEventType.AllyBuff, Id = h.NetId, Other = caster != null ? caster.NetId : (ushort)0, Step = source, Value = (uint)Mathf.Max(0f, msLeft) }, h.Position);
        }

        /// <summary>A ranged monster's windup ended: its projectile leaves `from` flying along `angleDeg` (already rounded to the wire step). Clients
        /// fly the same picture from the monster's shared MonsterRangedProfile; the hit itself arrives as a HeroHit.</summary>
        public static void MonsterShot(Monster m, Vector2 from, float angleDeg)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.MonsterShot, Id = m.NetId, X = NetQuantize.Pos(from.x), Y = NetQuantize.Pos(from.y), Angle = NetQuantize.Angle(angleDeg) }, from);
        }

        public static void BossSpawned(Monster m)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.BossSpawned, Id = m.NetId }, m.Feet, 0, true);
        }

        public static void BossDied(Monster m)
        {
            if (!Active) return;
            Add(new NetEvent { Type = NetEventType.BossDied, Id = m.NetId }, m.Feet, 0, true);
        }

        /// <summary>Paper-doll data of a hero: art tier + enhance level of the weapon / offhand, art tier of armour / gloves / boots (255 = nothing worn).</summary>
        public static NetAppearance AppearanceOf(HeroController h)
        {
            PlayerState p = h.Rpg;
            Item w = p.GetEquipped(Slots.Weapon), o = p.GetEquipped(Slots.Offhand);
            return new NetAppearance
            {
                WeaponTier = w != null ? (byte)ItemInfo.ArtTier(w) : (byte)255,
                OffTier = o != null ? (byte)ItemInfo.ArtTier(o) : (byte)255,
                EnhanceBand = (byte)(Mathf.Clamp(w != null ? w.enhance : 0, 0, 15) | (Mathf.Clamp(o != null ? o.enhance : 0, 0, 15) << 4)),
                Flags = 0, // reserved: was the Mechanic blue-FX bit (key C, removed 16/11); kept so the wire layout of protocol 20 stays
                PetId = PetConfig.WireId(p.PetId),
                ArmorTier = WireTier(p.GetEquipped(Slots.Armor)),
                GlovesTier = WireTier(p.GetEquipped(Slots.Gloves)),
                BootsTier = WireTier(p.GetEquipped(Slots.Boots)),
                HairStyle = h.NetHairStyle,
                MountId = h.NetMountId,
                HairColor = CharacterAppearanceData.ColorToWire(p.Appearance != null ? p.Appearance.hairColorIndex : -1), // 255 = not chosen: viewers pick from the name hash
                OutfitColor = CharacterAppearanceData.ColorToWire(p.Appearance != null ? p.Appearance.outfitColorIndex : -1),
                Headgear = (byte)(p.Appearance != null ? p.Appearance.equippedHeadgearId : 0),
                Wings = (byte)Rpg.WingsCatalog.IdOf(p.GetEquipped(Rpg.Slots.Wings)),
                FaceStyle = (byte)(p.Appearance != null ? Mathf.Clamp(p.Appearance.faceStyle, 0, CharacterAppearanceData.MaxFaceStyle) : 0),
                EyeColor = CharacterAppearanceData.ColorToWire(p.Appearance != null ? p.Appearance.eyeColorIndex : -1), // 255 = the face's own iris colour
            };
        }

        static byte WireTier(Item item) { return item != null ? (byte)ItemInfo.ArtTier(item) : (byte)255; }

        /// <summary>Art tier from the wire (255 = nothing worn => -1).</summary>
        public static int TierOfWire(byte b) { return b == 255 ? -1 : b; }

        /// <summary>Stub equipment items for HeroRenderer.SetEquipmentGear built from replicated appearance data (null = empty hand).</summary>
        public static void ItemsFromAppearance(NetAppearance a, string classId, out Item weapon, out Item offhand)
        {
            weapon = a.WeaponTier == 255 ? null : new Item { slot = Slots.Weapon, classId = classId, itemLevel = a.WeaponTier * 10, enhance = a.EnhanceBand & 15, rarity = "common" };
            offhand = a.OffTier == 255 ? null : new Item { slot = Slots.Offhand, classId = classId, itemLevel = a.OffTier * 10, enhance = a.EnhanceBand >> 4, rarity = "common" };
        }
    }
}
