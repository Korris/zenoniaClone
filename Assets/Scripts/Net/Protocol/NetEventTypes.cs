using LiteNetLib.Utils;

namespace ZenoniaProto.Net
{
    public enum NetEventType : byte
    {
        AttackStep = 1, BoltFired = 2, BoltEnd = 3, MonsterHit = 4, HeroHit = 5, SkillCast = 6, HeroDied = 7, HeroRespawned = 8,
        ExpGain = 9, LevelUp = 10, PotionUsed = 11, AppearanceChanged = 12, Toast = 13, BossSpawned = 14, BossDied = 15, AllyBuff = 16, TurretShot = 17,
        WantedSkillTelegraph = 18, MonsterShot = 19, PetSkill = 20, PetCapturable = 21, HeroStatus = 22,
        CardDrop = 23, // owner only: a monster card dropped (Step = CardTable index, Flags bit0 = new in the Album, bit1 = stack full: sold for gold, bit2 = stack full and Gold at the cap: the copy was skipped); the client shows the toast
    }

    /// <summary>Hero paper-doll data replicated to every viewer: weapon / offhand tier, enhance glow band, flag bits (1 = mechanic blue), the pet
    /// (0 = none, see PetConfig.WireId) and the art tier of the worn armour / gloves / boots (255 = nothing in that slot; ArmorLooks).</summary>
    public struct NetAppearance
    {
        public byte WeaponTier, OffTier, EnhanceBand, Flags, PetId, ArmorTier, GlovesTier, BootsTier, HairStyle; // HairStyle: head layer style (HeroHeadLayer), wraps on the client
        public byte HairColor, OutfitColor, Headgear; // CharacterAppearanceData: palette indices (255 = not chosen: the client picks from the name hash), headgear id (0 = none)
        public byte MountId;                          // protocol 41: ridden mount = MountRules.All index + 1, 0 = on foot
        public byte FaceStyle, EyeColor;              // protocol 39: CharacterAppearanceData.faceStyle, eyeColorIndex (255 = the face's own iris colour)
        public byte Wings;                            // protocol 42: worn wings = WingsCatalog id, 0 = none (cosmetic, the hero hovers)
        public void Write(NetDataWriter w) { w.Put(WeaponTier); w.Put(OffTier); w.Put(EnhanceBand); w.Put(Flags); w.Put(PetId); w.Put(ArmorTier); w.Put(GlovesTier); w.Put(BootsTier); w.Put(HairStyle); w.Put(HairColor); w.Put(OutfitColor); w.Put(Headgear); w.Put(FaceStyle); w.Put(EyeColor); w.Put(MountId); w.Put(Wings); }
        public static NetAppearance Read(NetDataReader r) { return new NetAppearance { WeaponTier = r.GetByte(), OffTier = r.GetByte(), EnhanceBand = r.GetByte(), Flags = r.GetByte(), PetId = r.GetByte(), ArmorTier = r.GetByte(), GlovesTier = r.GetByte(), BootsTier = r.GetByte(), HairStyle = r.GetByte(), HairColor = r.GetByte(), OutfitColor = r.GetByte(), Headgear = r.GetByte(), FaceStyle = r.GetByte(), EyeColor = r.GetByte(), MountId = r.GetByte(), Wings = r.GetByte() }; }
    }

    /// <summary>
    /// SkillCast event packing: Step = (rank &lt;&lt; 3) | skill index (0-7), Other = cast salt (low 16 bits of the caster's input step: server and every
    /// client seed the same rain pattern from it), X/Y = where the caster stood, Facing = its facing.
    /// </summary>
    public static class SkillCastCode
    {
        /// <summary>Flags bit: Value carries the Ground skill's centre (protocol 38): X in the high 16 bits, Y in the low 16 (NetQuantize.Pos shorts).</summary>
        public const byte HasGround = 1;

        public static void SetGround(ref NetEvent e, float x, float y)
        {
            e.Flags |= HasGround;
            e.Value = ((uint)(ushort)NetQuantize.Pos(x) << 16) | (ushort)NetQuantize.Pos(y);
        }

        public static bool TryGround(NetEvent e, out float x, out float y)
        {
            x = y = 0f;
            if ((e.Flags & HasGround) == 0) return false;
            x = NetQuantize.Pos((short)(e.Value >> 16)); y = NetQuantize.Pos((short)(e.Value & 0xFFFF));
            return true;
        }

        public static byte Pack(int index, int rank) { return (byte)((System.Math.Min(15, System.Math.Max(1, rank)) << 3) | (index & 7)); }
        public static int Index(byte step) { return step & 7; }
        public static int Rank(byte step) { return System.Math.Max(1, step >> 3); }
    }

    /// <summary>
    /// HeroStatus event packing (protocol 25): Step = status kind (low 7 bits, ZenoniaProto.Rpg.StatusKind) | Drained (0x80: Venom Drain just took
    /// it, the client flashes the hero), Value = ms the status has left on the server (0 = removed). Sent only when it changes (apply / refresh /
    /// cure), never per tick: clients count down themselves (HeroController.PoisonMsLeft).
    /// </summary>
    public static class HeroStatusCode
    {
        public const byte Drained = 0x80;
        public static byte Pack(int kind, bool drained) { return (byte)((kind & 0x7F) | (drained ? Drained : 0)); }
        public static int Kind(byte step) { return step & 0x7F; }
        public static bool IsDrained(byte step) { return (step & Drained) != 0; }
    }

    /// <summary>MonsterHit flag bits.</summary>
    public static class HitFlags { public const byte Crit = 1, Finisher = 2, Quiet = 4, Pet = 8, PetSkill = 16; } // Pet: a companion's basic attack (teal number), PetSkill: its skill (pale gold)

    /// <summary>
    /// One gameplay event (reliable, AOI filtered). A single union struct: every type uses a subset of the fields (see Write); the batch
    /// carries the server time so clients play events at render time.
    /// </summary>
    public struct NetEvent
    {
        public NetEventType Type;
        /// <summary>Subject entity: hero / monster / bolt id depending on Type.</summary>
        public ushort Id;
        /// <summary>Second entity (PetSkill: Id = the owner hero, Other = the target monster or 0, Step = PetSkillKind): source hero (MonsterHit), source monster (HeroHit), owner hero (BoltFired), target (SkillCast), target monster (TurretShot, Id = the turret). MonsterShot: Id = the shooting monster, X/Y = where the shot starts, Angle = its direction.</summary>
        public ushort Other;
        public ushort Dmg, HpLeft;
        public short X, Y;
        public byte Step, Facing, Angle, Flags;
        public sbyte KnockX, KnockY;
        public uint Value;
        public NetAppearance Look;
        public string Text;

        public void Write(NetDataWriter w)
        {
            w.Put((byte)Type);
            switch (Type)
            {
                case NetEventType.AttackStep: w.Put(Id); w.Put(Step); w.Put(Facing); break;
                case NetEventType.BoltFired: w.Put(Id); w.Put(Other); w.Put(Step); w.Put(X); w.Put(Y); w.Put(Angle); w.Put(Flags); break;
                case NetEventType.BoltEnd: w.Put(Id); w.Put(X); w.Put(Y); w.Put(Flags); break;
                case NetEventType.MonsterHit: w.Put(Id); w.Put(Other); w.Put(Dmg); w.Put(HpLeft); w.Put(Flags); w.Put(KnockX); w.Put(KnockY); break;
                case NetEventType.HeroHit: w.Put(Id); w.Put(Dmg); w.Put(Other); break;
                case NetEventType.SkillCast: w.Put(Id); w.Put(Step); w.Put(X); w.Put(Y); w.Put(Facing); w.Put(Other); w.Put(Flags); if ((Flags & SkillCastCode.HasGround) != 0) w.Put(Value); break;
                case NetEventType.HeroDied: w.Put(Id); w.Put(X); w.Put(Y); break;
                case NetEventType.HeroRespawned: w.Put(Id); w.Put(X); w.Put(Y); w.Put(Other); break; // Other = the ally whose Divine Ascension raised it (0 = returned to town), protocol 43
                case NetEventType.ExpGain: w.Put(Value); w.Put(Step); break;
                case NetEventType.LevelUp: w.Put(Id); w.Put(Step); break;
                case NetEventType.PotionUsed: w.Put(Id); w.Put(Step); break;
                case NetEventType.AppearanceChanged: w.Put(Id); Look.Write(w); break;
                case NetEventType.Toast: w.Put(Text ?? "", NetProtocol.MaxTextLength); w.Put(Value); break;
                case NetEventType.BossSpawned:
                case NetEventType.BossDied: w.Put(Id); break;
                case NetEventType.AllyBuff: w.Put(Id); w.Put(Other); w.Put(Step); w.Put(Value); break;
                case NetEventType.TurretShot: w.Put(Id); w.Put(Other); w.Put(X); w.Put(Y); break;
                case NetEventType.WantedSkillTelegraph: w.Put(Id); w.Put(Step); w.Put(X); w.Put(Y); w.Put(Angle); w.Put(Value); break;
                case NetEventType.MonsterShot: w.Put(Id); w.Put(X); w.Put(Y); w.Put(Angle); break;
                case NetEventType.PetSkill: w.Put(Id); w.Put(Other); w.Put(Step); break;
                case NetEventType.PetCapturable: w.Put(Id); w.Put(X); w.Put(Y); w.Put(Step); w.Put(Value); break; // a fallen boss may be caught: Id = its NetId, Value = ms left, Step = 1 Wanted
                case NetEventType.CardDrop: w.Put(Step); w.Put(Flags); break;
                case NetEventType.HeroStatus: w.Put(Id); w.Put(Step); w.Put(Value); break; // wanted boss status on a hero: Step = HeroStatusCode, Value = ms left (0 = gone)
            }
        }

        /// <summary>Reads one event; returns false for an unknown type (the rest of the batch is then unreadable).</summary>
        public static bool TryRead(NetDataReader r, out NetEvent e)
        {
            e = new NetEvent { Type = (NetEventType)r.GetByte() };
            switch (e.Type)
            {
                case NetEventType.AttackStep: e.Id = r.GetUShort(); e.Step = r.GetByte(); e.Facing = r.GetByte(); break;
                case NetEventType.BoltFired: e.Id = r.GetUShort(); e.Other = r.GetUShort(); e.Step = r.GetByte(); e.X = r.GetShort(); e.Y = r.GetShort(); e.Angle = r.GetByte(); e.Flags = r.GetByte(); break;
                case NetEventType.BoltEnd: e.Id = r.GetUShort(); e.X = r.GetShort(); e.Y = r.GetShort(); e.Flags = r.GetByte(); break;
                case NetEventType.MonsterHit: e.Id = r.GetUShort(); e.Other = r.GetUShort(); e.Dmg = r.GetUShort(); e.HpLeft = r.GetUShort(); e.Flags = r.GetByte(); e.KnockX = r.GetSByte(); e.KnockY = r.GetSByte(); break;
                case NetEventType.HeroHit: e.Id = r.GetUShort(); e.Dmg = r.GetUShort(); e.Other = r.GetUShort(); break;
                case NetEventType.SkillCast: e.Id = r.GetUShort(); e.Step = r.GetByte(); e.X = r.GetShort(); e.Y = r.GetShort(); e.Facing = r.GetByte(); e.Other = r.GetUShort(); e.Flags = r.GetByte(); if ((e.Flags & SkillCastCode.HasGround) != 0) e.Value = r.GetUInt(); break;
                case NetEventType.HeroDied: e.Id = r.GetUShort(); e.X = r.GetShort(); e.Y = r.GetShort(); break;
                case NetEventType.HeroRespawned: e.Id = r.GetUShort(); e.X = r.GetShort(); e.Y = r.GetShort(); e.Other = r.GetUShort(); break;
                case NetEventType.ExpGain: e.Value = r.GetUInt(); e.Step = r.GetByte(); break;
                case NetEventType.LevelUp: e.Id = r.GetUShort(); e.Step = r.GetByte(); break;
                case NetEventType.PotionUsed: e.Id = r.GetUShort(); e.Step = r.GetByte(); break;
                case NetEventType.AppearanceChanged: e.Id = r.GetUShort(); e.Look = NetAppearance.Read(r); break;
                case NetEventType.Toast: e.Text = r.GetString(NetProtocol.MaxTextLength); e.Value = r.GetUInt(); break;
                case NetEventType.BossSpawned:
                case NetEventType.BossDied: e.Id = r.GetUShort(); break;
                case NetEventType.AllyBuff: e.Id = r.GetUShort(); e.Other = r.GetUShort(); e.Step = r.GetByte(); e.Value = r.GetUInt(); break;
                case NetEventType.TurretShot: e.Id = r.GetUShort(); e.Other = r.GetUShort(); e.X = r.GetShort(); e.Y = r.GetShort(); break;
                case NetEventType.WantedSkillTelegraph: e.Id = r.GetUShort(); e.Step = r.GetByte(); e.X = r.GetShort(); e.Y = r.GetShort(); e.Angle = r.GetByte(); e.Value = r.GetUInt(); break;
                case NetEventType.MonsterShot: e.Id = r.GetUShort(); e.X = r.GetShort(); e.Y = r.GetShort(); e.Angle = r.GetByte(); break;
                case NetEventType.PetSkill: e.Id = r.GetUShort(); e.Other = r.GetUShort(); e.Step = r.GetByte(); break;
                case NetEventType.PetCapturable: e.Id = r.GetUShort(); e.X = r.GetShort(); e.Y = r.GetShort(); e.Step = r.GetByte(); e.Value = r.GetUInt(); break;
                case NetEventType.HeroStatus: e.Id = r.GetUShort(); e.Step = r.GetByte(); e.Value = r.GetUInt(); break;
                case NetEventType.CardDrop: e.Step = r.GetByte(); e.Flags = r.GetByte(); break;
                default: return false;
            }
            return true;
        }
    }
}
