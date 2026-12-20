using System.Collections.Generic;
using LiteNetLib.Utils;
using Xunit;
using ZenoniaProto.Net;

public class MessageRoundTripTests
{
    static NetDataReader Reader(NetDataWriter w, byte expectedOp)
    {
        var r = new NetDataReader(); r.SetSource(w.CopyData());
        byte op; Assert.True(NetMessageReader.ReadOpcode(r, out op)); Assert.Equal(expectedOp, op);
        return r;
    }

    [Fact]
    public void Hello()
    {
        var w = new NetDataWriter();
        NetMessageWriter.Hello(w, new HelloMsg { Version = NetProtocol.Version, Name = "Tay", HeroClass = 3, Token = "dev-key" });
        HelloMsg m; Assert.True(NetMessageReader.TryHello(Reader(w, NetOp.Hello), out m));
        Assert.Equal("Tay", m.Name); Assert.Equal(3, m.HeroClass); Assert.Equal("dev-key", m.Token); Assert.Equal(NetProtocol.Version, m.Version);
    }

    [Fact]
    public void AimHintRoundTripsAndRejectsTruncated()
    {
        var w = new NetDataWriter();
        new AimHintMsg { Epoch = 3, MonsterId = 513 }.Write(w);
        AimHintMsg m; Assert.True(AimHintMsg.TryRead(Reader(w, NetOp.AimHint), out m));
        Assert.Equal(3, m.Epoch); Assert.Equal(513, m.MonsterId);
        Assert.Equal(4, w.Length); // opcode + epoch + id (2 B)
        w.Reset(); w.Put(NetOp.AimHint); w.Put((byte)1);
        Assert.False(AimHintMsg.TryRead(Reader(w, NetOp.AimHint), out m));
    }

    [Fact]
    public void InputPacketCarriesFramesAtTwoBytesEach()
    {
        var w = new NetDataWriter();
        var frames = new[]
        {
            new InputFrame { Seq = 7, Bits = InputBits.Left | InputBits.Skill },
            new InputFrame { Seq = 8 }, new InputFrame { Seq = 9, Bits = InputBits.Up | InputBits.Attack | InputBits.MpPotion },
        };
        NetMessageWriter.Input(w, 9, 41, frames, 3);
        Assert.Equal(1 + 1 + 2 + 2 + 1 + 3 * InputFrame.WireBytes + 1, w.Length); // + the aim mask byte (protocol 38, no aimed frame here)
        var buf = new InputFrame[NetProtocol.MaxInputFrames]; byte epoch; ushort ack; int n;
        Assert.True(NetMessageReader.TryInput(Reader(w, NetOp.Input), out epoch, out ack, buf, out n));
        Assert.Equal(9, epoch); Assert.Equal(41, ack); Assert.Equal(3, n);
        Assert.Equal(7u, buf[0].Seq); Assert.Equal(8u, buf[1].Seq); Assert.Equal(9u, buf[2].Seq);
        Assert.Equal(frames[0].Bits, buf[0].Bits); Assert.Equal(frames[2].Bits, buf[2].Bits);
    }

    [Fact]
    public void InputSequenceWrapsAtSixteenBits()
    {
        var w = new NetDataWriter();
        var frames = new[] { new InputFrame { Seq = 65535 }, new InputFrame { Seq = 65536 }, new InputFrame { Seq = 65537 } };
        NetMessageWriter.Input(w, 0, 0, frames, 3);
        var buf = new InputFrame[NetProtocol.MaxInputFrames]; byte epoch; ushort ack; int n;
        Assert.True(NetMessageReader.TryInput(Reader(w, NetOp.Input), out epoch, out ack, buf, out n));
        Assert.Equal(65535u, buf[0].Seq); Assert.Equal(0u, buf[1].Seq); Assert.Equal(1u, buf[2].Seq);
    }

    [Fact]
    public void InputRejectsBadFrameCountsAndTruncation()
    {
        var w = new NetDataWriter(); var buf = new InputFrame[NetProtocol.MaxInputFrames]; byte epoch; ushort ack; int n;
        w.Put(NetOp.Input); w.Put((byte)0); w.Put((ushort)1); w.Put((ushort)1); w.Put((byte)0);
        Assert.False(NetMessageReader.TryInput(Reader(w, NetOp.Input), out epoch, out ack, buf, out n));
        w.Reset(); w.Put(NetOp.Input); w.Put((byte)0); w.Put((ushort)1); w.Put((ushort)1); w.Put((byte)(NetProtocol.MaxInputFrames + 1));
        Assert.False(NetMessageReader.TryInput(Reader(w, NetOp.Input), out epoch, out ack, buf, out n));
        w.Reset(); w.Put(NetOp.Input); w.Put((byte)0); w.Put((ushort)1); w.Put((ushort)1); w.Put((byte)2); w.Put((ushort)5);
        Assert.False(NetMessageReader.TryInput(Reader(w, NetOp.Input), out epoch, out ack, buf, out n));
    }

    [Fact]
    public void PartyRequestRoundTripsAndABadOpIsRejected()
    {
        var w = new NetDataWriter();
        foreach (PartyOp op in new[] { PartyOp.Invite, PartyOp.CancelInvite, PartyOp.Accept, PartyOp.Decline, PartyOp.Leave, PartyOp.Kick })
        {
            new PartyRequestMsg { Op = op, Target = 513 }.Write(w);
            PartyRequestMsg m; Assert.True(PartyRequestMsg.TryRead(Reader(w, NetOp.PartyRequest), out m));
            Assert.Equal(op, m.Op); Assert.Equal(513, m.Target);
        }
        w.Reset(); w.Put(NetOp.PartyRequest); w.Put((byte)((byte)PartyOp.Kick + 1)); w.Put((ushort)1);
        PartyRequestMsg bad; Assert.False(PartyRequestMsg.TryRead(Reader(w, NetOp.PartyRequest), out bad));
        w.Reset(); w.Put(NetOp.PartyRequest); w.Put((byte)PartyOp.Kick);
        Assert.False(PartyRequestMsg.TryRead(Reader(w, NetOp.PartyRequest), out bad)); // truncated
    }

    [Fact]
    public void PartyNoticeRoundTripsAndBadDetailsAreRejected()
    {
        var w = new NetDataWriter();
        new PartyNoticeMsg { Kind = PartyNoticeKind.InviteIn, Other = 77, Name = "Tay", MsLeft = PartyBook.InviteMs }.Write(w);
        PartyNoticeMsg m; Assert.True(PartyNoticeMsg.TryRead(Reader(w, NetOp.PartyNotice), out m));
        Assert.Equal(PartyNoticeKind.InviteIn, m.Kind); Assert.Equal(77, m.Other); Assert.Equal("Tay", m.Name); Assert.Equal(30000, m.MsLeft);

        new PartyNoticeMsg { Kind = PartyNoticeKind.Disbanded }.Write(w);
        Assert.True(PartyNoticeMsg.TryRead(Reader(w, NetOp.PartyNotice), out m)); Assert.Equal(PartyNoticeKind.Disbanded, m.Kind); Assert.Equal("", m.Name);

        new PartyNoticeMsg { Kind = PartyNoticeKind.OutClosed, Detail = (byte)PartyInviteEnd.Offline + 1 }.Write(w);
        Assert.False(PartyNoticeMsg.TryRead(Reader(w, NetOp.PartyNotice), out m));
        new PartyNoticeMsg { Kind = PartyNoticeKind.Failed, Detail = (byte)PartyFail.NotMember + 1 }.Write(w);
        Assert.False(PartyNoticeMsg.TryRead(Reader(w, NetOp.PartyNotice), out m));
        new PartyNoticeMsg { Kind = (PartyNoticeKind)((byte)PartyNoticeKind.Disbanded + 1) }.Write(w);
        Assert.False(PartyNoticeMsg.TryRead(Reader(w, NetOp.PartyNotice), out m));
    }

    [Fact]
    public void PartyRosterRoundTripsCapsAndRefusesTooMany()
    {
        var w = new NetDataWriter();
        var members = new PartyMemberInfo[PartyBook.MaxMembers + 2];
        for (int i = 0; i < members.Length; i++) members[i] = new PartyMemberInfo { PlayerId = (ushort)(i + 1), Name = "Member" + i, HeroClass = 4, Level = 60, Hp = 1200, MaxHp = 65535, MapId = "emberfenMarsh" };
        new PartyRosterMsg { Members = members }.Write(w);
        PartyRosterMsg m; Assert.True(PartyRosterMsg.TryRead(Reader(w, NetOp.PartyRoster), out m));
        Assert.Equal(PartyBook.MaxMembers, m.Members.Length);
        Assert.Equal(1, m.Members[0].PlayerId); Assert.Equal("Member4", m.Members[4].Name); Assert.Equal(4, m.Members[1].HeroClass); Assert.Equal(60, m.Members[1].Level);
        Assert.Equal(1200, m.Members[2].Hp); Assert.Equal(65535, m.Members[2].MaxHp); Assert.Equal("emberfenMarsh", m.Members[3].MapId);

        new PartyRosterMsg().Write(w);
        Assert.True(PartyRosterMsg.TryRead(Reader(w, NetOp.PartyRoster), out m)); Assert.Empty(m.Members);

        w.Reset(); w.Put(NetOp.PartyRoster); w.Put((byte)(PartyBook.MaxMembers + 1));
        Assert.False(PartyRosterMsg.TryRead(Reader(w, NetOp.PartyRoster), out m));
        w.Reset(); w.Put(NetOp.PartyRoster); w.Put((byte)1); w.Put((ushort)1);
        Assert.False(PartyRosterMsg.TryRead(Reader(w, NetOp.PartyRoster), out m)); // truncated
    }

    [Fact]
    public void SkillInvActionsRoundTripAndOneBeyondTheLastIsRejected()
    {
        var w = new NetDataWriter();
        foreach (InvOp op in new[] { InvOp.SkillLearn, InvOp.SkillAssign, InvOp.SkillRespec })
        {
            NetMessageWriter.InvAction(w, new InvActionMsg { ReqId = 5, Op = op, ItemUid = "3", Slot = 255 });
            InvActionMsg m; Assert.True(NetMessageReader.TryInvAction(Reader(w, NetOp.InvAction), out m));
            Assert.Equal(op, m.Op); Assert.Equal("3", m.ItemUid); Assert.Equal(255, m.Slot);
        }
        NetMessageWriter.InvAction(w, new InvActionMsg { ReqId = 6, Op = InvOp.PotionBuy, ItemUid = "apothecaryNara", Slot = 5 });
        InvActionMsg buy; Assert.True(NetMessageReader.TryInvAction(Reader(w, NetOp.InvAction), out buy));
        Assert.Equal(InvOp.PotionBuy, buy.Op); Assert.Equal("apothecaryNara", buy.ItemUid); Assert.Equal((byte)5, buy.Slot);
        NetMessageWriter.InvAction(w, new InvActionMsg { ReqId = 7, Op = InvOp.HairStyle, ItemUid = "", Slot = 3 });
        InvActionMsg hair; Assert.True(NetMessageReader.TryInvAction(Reader(w, NetOp.InvAction), out hair));
        Assert.Equal(InvOp.HairStyle, hair.Op); Assert.Equal((byte)3, hair.Slot);
        NetMessageWriter.InvAction(w, new InvActionMsg { ReqId = 8, Op = InvOp.GearBuy, ItemUid = "smithBram", Slot = 9 });
        InvActionMsg gear; Assert.True(NetMessageReader.TryInvAction(Reader(w, NetOp.InvAction), out gear));
        Assert.Equal(InvOp.GearBuy, gear.Op); Assert.Equal("smithBram", gear.ItemUid); Assert.Equal((byte)9, gear.Slot);
        NetMessageWriter.InvAction(w, new InvActionMsg { ReqId = 8, Op = InvOp.Appearance, ItemUid = "255,-1,5", Slot = 0 }); // the longest look text fits the uid field
        InvActionMsg look; Assert.True(NetMessageReader.TryInvAction(Reader(w, NetOp.InvAction), out look));
        Assert.Equal(InvOp.Appearance, look.Op); Assert.Equal("255,-1,5", look.ItemUid);
        foreach (InvOp op in new[] { InvOp.PetEquip, InvOp.PetStarUp, InvOp.GachaPull, InvOp.GachaExchange, InvOp.PetLevelUp, InvOp.PetConvertShards, InvOp.GachaBuyCoins, InvOp.BallBuy, InvOp.PetCapture, InvOp.Appearance }) // pets (protocol 20-21), look (23)
        {
            NetMessageWriter.InvAction(w, new InvActionMsg { ReqId = 9, Op = op, ItemUid = "", Slot = 10 });
            InvActionMsg pet; Assert.True(NetMessageReader.TryInvAction(Reader(w, NetOp.InvAction), out pet));
            Assert.Equal(op, pet.Op); Assert.Equal((byte)10, pet.Slot);
        }
        foreach (InvOp op in new[] { InvOp.ChestOpen, InvOp.WaypointTouch, InvOp.WaypointWarp }) // Rootburrow V5 (26): chest / crystal ids, "from>to" fits the uid field
        {
            NetMessageWriter.InvAction(w, new InvActionMsg { ReqId = 10, Op = op, ItemUid = "rootburrow3>rootburrow-exit", Slot = 0 });
            InvActionMsg d; Assert.True(NetMessageReader.TryInvAction(Reader(w, NetOp.InvAction), out d));
            Assert.Equal(op, d.Op); Assert.Equal("rootburrow3>rootburrow-exit", d.ItemUid);
        }
        foreach (InvOp op in new[] { InvOp.GemConvert, InvOp.GemSocket, InvOp.GemRemove, InvOp.AlbumClaim, InvOp.CardSell, InvOp.CardLock, InvOp.CardHelp }) // Soul Gems (28), card window ops (29): item uid fits, the gem rides in Slot as GemSockets.Code (0..79)
        {
            NetMessageWriter.InvAction(w, new InvActionMsg { ReqId = 11, Op = op, ItemUid = "weapon-zzzzzz1234", Slot = 79 });
            InvActionMsg g; Assert.True(NetMessageReader.TryInvAction(Reader(w, NetOp.InvAction), out g));
            Assert.Equal(op, g.Op); Assert.Equal("weapon-zzzzzz1234", g.ItemUid); Assert.Equal((byte)79, g.Slot);
        }
        Assert.Equal(InvOp.MountPick, InvOpInfo.Last); Assert.Equal((byte)37, (byte)InvOp.MountBuy); Assert.Equal((byte)38, (byte)InvOp.GemShopBuy); Assert.Equal((byte)39, (byte)InvOp.MountPick); Assert.True(InvOpInfo.IsAccountOp(InvOp.MountBuy) && InvOpInfo.IsAccountOp(InvOp.GemShopBuy) && !InvOpInfo.IsAccountOp(InvOp.MountPick)); Assert.Equal((byte)35, (byte)InvOp.CardLock); Assert.Equal((byte)36, (byte)InvOp.CardHelp); // CardHelp is appended, CardLock keeps its number
        Assert.True(InvOpInfo.IsAccountOp(InvOp.GachaPull) && InvOpInfo.IsAccountOp(InvOp.PetBuy) && InvOpInfo.IsAccountOp(InvOp.BallBuy) && InvOpInfo.IsAccountOp(InvOp.PetLevelUp) && !InvOpInfo.IsAccountOp(InvOp.PetEquip) && !InvOpInfo.IsAccountOp(InvOp.PetCapture));
        w.Reset(); w.Put(NetOp.InvAction); w.Put(1u); w.Put((byte)InvOpInfo.Last + 1); w.Put("x"); w.Put((byte)0);
        InvActionMsg bad; Assert.False(NetMessageReader.TryInvAction(Reader(w, NetOp.InvAction), out bad));
        Assert.Equal(43, NetProtocol.Version); // 43: HeroRespawned.Other (reviving ally), NetOp.Revive = return to town. 42: equipment slot 8 = wings, GearBuy wings entries (200 + id), NetAppearance.Wings. 41: InputBits.Mounted + NetAppearance.MountId. 40: Star Gem + account mounts (InvOp MountBuy / GemShopBuy / MountPick, AccountJson mounts + gems). 39: NetAppearance FaceStyle + EyeColor. 38: Ground skill aim in Input frames + SkillCast ground centre. 37: NetOp.AimHint (AimHintMsg). 36: Taurus V4 world (no layout change). 35: DuelOp PlayNpc / SkipScript, DuelStateMsg Npc + ScriptStep, DuelFail NoQuest / TooFar / ScriptMove, cardHelp bit 2. 34: InvOp.CardHelp (Card Master first-time hint), DuelFail.NoStakes. 33: Ranked (DuelOp QueueRanked / LeaveQueue, NetOp.DuelRanked, DuelStateMsg Ranked flags + LpChange). 32: Card Duel v2 (no NPC, stakes + winner picks 1 card, DuelOp renumbered). 31: Card Duel PvP + Card Wager (DuelOp Challenge..LeaveLobby, DuelLobbyMsg, Place Turn / Card). 30: NetOp.DuelRequest / DuelNotice / DuelState (Card Duel), CardSell Slot 0 = all spare. 29: InvOp AlbumClaim / CardSell / CardLock. 28: InvOp GemConvert / GemSocket / GemRemove, TradeItemView.Sockets + TradeFail.Socketed, CardDrop flag bit1. 27: NetEventType.CardDrop (monster cards). 26: InvOp ChestOpen / WaypointTouch / WaypointWarp (Rootburrow V5). 25: NetEventType.HeroStatus (wanted boss poison). 24: headgear slot + hat shop entries. 23: NetAppearance hair / outfit colour + headgear, InvOp.Appearance. 22: NetOp.WantedStatus (WantedStatusTests)
    }

    [Fact]
    public void InvActionRoundTripAndBadOpRejected()
    {
        var w = new NetDataWriter();
        NetMessageWriter.InvAction(w, new InvActionMsg { ReqId = 99, Op = InvOp.Enhance, ItemUid = "abc-123", Slot = 2 });
        InvActionMsg m; Assert.True(NetMessageReader.TryInvAction(Reader(w, NetOp.InvAction), out m));
        Assert.Equal(99u, m.ReqId); Assert.Equal(InvOp.Enhance, m.Op); Assert.Equal("abc-123", m.ItemUid); Assert.Equal(2, m.Slot);
        w.Reset(); w.Put(NetOp.InvAction); w.Put(1u); w.Put((byte)77); w.Put("x"); w.Put((byte)0);
        Assert.False(NetMessageReader.TryInvAction(Reader(w, NetOp.InvAction), out m));
    }

    [Fact]
    public void InputFrameCarriesTheSkillIndexInTheSameTwoBytes()
    {
        var w = new NetDataWriter();
        var frames = new[]
        {
            new InputFrame { Seq = 1, Bits = InputBits.WithSkill(InputBits.Right, 7) },
            new InputFrame { Seq = 2, Bits = InputBits.WithSkill(InputBits.Attack | InputBits.MpPotion, 0) },
            new InputFrame { Seq = 3, Bits = InputBits.Up },
        };
        NetMessageWriter.Input(w, 0, 0, frames, 3);
        Assert.Equal(1 + 1 + 2 + 2 + 1 + 3 * InputFrame.WireBytes + 1, w.Length); // + the aim mask byte (protocol 38, no aimed frame here)
        var buf = new InputFrame[NetProtocol.MaxInputFrames]; byte epoch; ushort ack; int n;
        Assert.True(NetMessageReader.TryInput(Reader(w, NetOp.Input), out epoch, out ack, buf, out n));
        Assert.Equal(7, InputBits.SkillIndex(buf[0].Bits)); Assert.True((buf[0].Bits & InputBits.Right) != 0);
        Assert.Equal(0, InputBits.SkillIndex(buf[1].Bits)); Assert.True((buf[1].Bits & InputBits.MpPotion) != 0);
        Assert.Equal(-1, InputBits.SkillIndex(buf[2].Bits));
    }

    [Fact]
    public void WelcomeRejectDespawnSelfStateRpgState()
    {
        var w = new NetDataWriter();
        NetMessageWriter.Welcome(w, new WelcomeMsg { PlayerId = 12, HeroNetId = 300, Epoch = 1, MapId = "frostHollow", ServerTimeMs = 123456, TickRate = 30, SnapDiv = 2, PortalsLive = true });
        WelcomeMsg wm; Assert.True(NetMessageReader.TryWelcome(Reader(w, NetOp.Welcome), out wm));
        Assert.Equal(300, wm.HeroNetId); Assert.Equal(123456u, wm.ServerTimeMs); Assert.Equal(2, wm.SnapDiv); Assert.Equal(1, wm.Epoch); Assert.Equal("frostHollow", wm.MapId); Assert.True(wm.PortalsLive);

        NetMessageWriter.Reject(w, new RejectMsg { Reason = RejectReason.Version, Text = "old client" });
        RejectMsg rm; Assert.True(NetMessageReader.TryReject(Reader(w, NetOp.Reject), out rm));
        Assert.Equal(RejectReason.Version, rm.Reason); Assert.Equal("old client", rm.Text);

        NetMessageWriter.Despawn(w, new DespawnMsg { Id = 55, Cause = DespawnCause.PickedUp });
        DespawnMsg dm; Assert.True(NetMessageReader.TryDespawn(Reader(w, NetOp.Despawn), out dm));
        Assert.Equal(55, dm.Id); Assert.Equal(DespawnCause.PickedUp, dm.Cause);

        NetMessageWriter.SelfState(w, new SelfStateMsg { Hp = 120, MaxHp = 200, Mp = 30, MaxMp = 60, Exp = 4000, Level = 9, SkillCds = new ushort[] { 0, 1500, 0, 0, 0, 0, 0, 65535 }, PetDurability = 987 });
        SelfStateMsg sm; Assert.True(NetMessageReader.TrySelfState(Reader(w, NetOp.SelfState), out sm));
        Assert.Equal(987, sm.PetDurability);
        Assert.Equal(120, sm.Hp); Assert.Equal(4000u, sm.Exp); Assert.Equal(8, sm.SkillCds.Length); Assert.Equal(1500, sm.SkillCds[1]); Assert.Equal(65535, sm.SkillCds[7]);
        Assert.Empty(sm.Buffs);

        NetMessageWriter.SelfState(w, new SelfStateMsg { Hp = 1, MaxHp = 2, Level = 1, Buffs = new[] { new NetBuff { Source = 33, Kind = 1, LeftMs = 9000, TotalMs = 12000 }, new NetBuff { Source = 34, Kind = 5, LeftMs = 65535, TotalMs = 65535 } } });
        Assert.True(NetMessageReader.TrySelfState(Reader(w, NetOp.SelfState), out sm));
        Assert.Equal(2, sm.Buffs.Length); Assert.Equal(33, sm.Buffs[0].Source); Assert.Equal(1, sm.Buffs[0].Kind); Assert.Equal(9000, sm.Buffs[0].LeftMs); Assert.Equal(12000, sm.Buffs[0].TotalMs); Assert.Equal(5, sm.Buffs[1].Kind);

        var manyBuffs = new NetBuff[NetProtocol.MaxSelfBuffs + 3];
        NetMessageWriter.SelfState(w, new SelfStateMsg { Buffs = manyBuffs });
        Assert.True(NetMessageReader.TrySelfState(Reader(w, NetOp.SelfState), out sm));
        Assert.Equal(NetProtocol.MaxSelfBuffs, sm.Buffs.Length);

        var evBuf = new NetDataWriter();
        new NetEvent { Type = NetEventType.AllyBuff, Id = 7, Other = 9, Step = 2, Value = 12000 }.Write(evBuf);
        var evRead = new NetDataReader(evBuf.CopyData());
        NetEvent ally; Assert.True(NetEvent.TryRead(evRead, out ally));
        Assert.Equal(NetEventType.AllyBuff, ally.Type); Assert.Equal(7, ally.Id); Assert.Equal(9, ally.Other); Assert.Equal(2, ally.Step); Assert.Equal(12000u, ally.Value);

        NetMessageWriter.RpgState(w, new RpgStateMsg { ReqId = 4, Result = 1, Text = "ok", SaveJson = "{\"a\":1}", AccountJson = "{\"tickets\":3}" });
        RpgStateMsg pm; Assert.True(NetMessageReader.TryRpgState(Reader(w, NetOp.RpgState), out pm));
        Assert.Equal("{\"a\":1}", pm.SaveJson);
        Assert.Equal("{\"tickets\":3}", pm.AccountJson);

        var petBuf = new NetDataWriter();
        new NetEvent { Type = NetEventType.PetSkill, Id = 12, Other = 340, Step = 3 }.Write(petBuf);
        NetEvent petSkill; Assert.True(NetEvent.TryRead(new NetDataReader(petBuf.CopyData()), out petSkill));
        Assert.Equal(NetEventType.PetSkill, petSkill.Type); Assert.Equal(12, petSkill.Id); Assert.Equal(340, petSkill.Other); Assert.Equal(3, petSkill.Step);
        petBuf.Reset();
        new NetEvent { Type = NetEventType.PetCapturable, Id = 77, X = -1200, Y = 640, Step = 1, Value = 45000 }.Write(petBuf); // a fallen Wanted Boss may be caught for 45 s
        NetEvent corpse; Assert.True(NetEvent.TryRead(new NetDataReader(petBuf.CopyData()), out corpse));
        Assert.Equal(NetEventType.PetCapturable, corpse.Type); Assert.Equal(77, corpse.Id); Assert.Equal(-1200, corpse.X); Assert.Equal(640, corpse.Y); Assert.Equal(1, corpse.Step); Assert.Equal(45000u, corpse.Value);
        // Protocol 25: wanted boss poison on a hero (HeroStatus), followed by another event in the same batch to prove the length is right.
        petBuf.Reset();
        new NetEvent { Type = NetEventType.HeroStatus, Id = 31, Step = HeroStatusCode.Pack(5, true), Value = 3999 }.Write(petBuf);
        new NetEvent { Type = NetEventType.BossDied, Id = 9 }.Write(petBuf);
        var rd = new NetDataReader(petBuf.CopyData());
        NetEvent st, next; Assert.True(NetEvent.TryRead(rd, out st)); Assert.True(NetEvent.TryRead(rd, out next));
        Assert.Equal(NetEventType.HeroStatus, st.Type); Assert.Equal(31, st.Id); Assert.Equal(3999u, st.Value);
        Assert.Equal(5, HeroStatusCode.Kind(st.Step)); Assert.True(HeroStatusCode.IsDrained(st.Step));
        Assert.False(HeroStatusCode.IsDrained(HeroStatusCode.Pack(5, false)));
        Assert.Equal(NetEventType.BossDied, next.Type); Assert.Equal(9, next.Id);
    }

    [Fact]
    public void SpawnPayloadsPerKind()
    {
        var w = new NetDataWriter(); SpawnMsg m;
        new SpawnMsg { Id = 1, Kind = EntityKind.Hero, Type = 2, X = NetQuantize.Pos(100.5f), Y = NetQuantize.Pos(50f), Facing = 3, PlayerId = 8, Name = "Bob", Level = 17, Look = new NetAppearance { WeaponTier = 3, OffTier = 2, EnhanceBand = 4, Flags = 1, PetId = 2, ArmorTier = 9, GlovesTier = 4, BootsTier = 255, HairStyle = 4, HairColor = 6, OutfitColor = 255, Headgear = 11, FaceStyle = 5, EyeColor = 255, MountId = 4 } }.Write(w);
        Assert.True(SpawnMsg.TryRead(Reader(w, NetOp.Spawn), out m));
        Assert.Equal("Bob", m.Name); Assert.Equal(17, m.Level); Assert.Equal(4, m.Look.EnhanceBand); Assert.Equal(2, m.Look.PetId); Assert.Equal(9, m.Look.ArmorTier); Assert.Equal(4, m.Look.GlovesTier); Assert.Equal(255, m.Look.BootsTier); Assert.Equal(4, m.Look.HairStyle); Assert.Equal(6, m.Look.HairColor); Assert.Equal(255, m.Look.OutfitColor); Assert.Equal(11, m.Look.Headgear); Assert.Equal(5, m.Look.FaceStyle); Assert.Equal(255, m.Look.EyeColor); Assert.Equal(4, m.Look.MountId); Assert.Equal(100.5f, NetQuantize.Pos(m.X));

        new SpawnMsg { Id = 2, Kind = EntityKind.Monster, Type = 5, Hp = 90, MaxHp = 120, State = 2 }.Write(w);
        Assert.True(SpawnMsg.TryRead(Reader(w, NetOp.Spawn), out m));
        Assert.Equal(90, m.Hp); Assert.Equal(120, m.MaxHp); Assert.Equal(2, m.State);

        new SpawnMsg { Id = 3, Kind = EntityKind.Loot, Type = 4, Amount = 250, ItemDefId = 77, Rarity = 3, Enhance = 5, OwnerPlayerId = 9, FreeAtMs = 987654 }.Write(w);
        Assert.True(SpawnMsg.TryRead(Reader(w, NetOp.Spawn), out m));
        Assert.Equal(250, m.Amount); Assert.Equal(9, m.OwnerPlayerId); Assert.Equal(987654u, m.FreeAtMs);

        new SpawnMsg { Id = 4, Kind = EntityKind.Turret, X = -8, Y = 96, Facing = 1, OwnerPlayerId = 12, Amount = 7350 }.Write(w);
        Assert.True(SpawnMsg.TryRead(Reader(w, NetOp.Spawn), out m));
        Assert.Equal(EntityKind.Turret, m.Kind); Assert.Equal(-8, m.X); Assert.Equal(96, m.Y); Assert.Equal(1, m.Facing); Assert.Equal(12, m.OwnerPlayerId); Assert.Equal(7350, m.Amount);
        w.Reset(); w.Put(NetOp.Spawn); w.Put((ushort)5); w.Put((byte)((byte)EntityKind.Turret + 1)); w.Put((byte)0); w.Put((short)0); w.Put((short)0); w.Put((byte)0);
        Assert.False(SpawnMsg.TryRead(Reader(w, NetOp.Spawn), out m));
    }

    [Fact]
    public void SpawnNameIsTruncatedToSixteenChars()
    {
        var w = new NetDataWriter(); SpawnMsg m;
        new SpawnMsg { Kind = EntityKind.Hero, Name = "ABCDEFGHIJKLMNOPQRSTUVWXYZ" }.Write(w);
        Assert.True(SpawnMsg.TryRead(Reader(w, NetOp.Spawn), out m));
        Assert.True(m.Name.Length <= NetProtocol.MaxNameLength);
    }

    [Fact]
    public void EveryEventTypeRoundTrips()
    {
        var events = new List<NetEvent>
        {
            new NetEvent { Type = NetEventType.AttackStep, Id = 1, Step = 2, Facing = 3 },
            new NetEvent { Type = NetEventType.BoltFired, Id = 2, Other = 1, Step = 3, X = -40, Y = 90, Angle = 128, Flags = 1 },
            new NetEvent { Type = NetEventType.BoltEnd, Id = 2, X = 10, Y = 20, Flags = 1 },
            new NetEvent { Type = NetEventType.MonsterHit, Id = 300, Other = 1, Dmg = 65000, HpLeft = 12, Flags = HitFlags.Crit | HitFlags.Quiet, KnockX = -30, KnockY = 127 },
            new NetEvent { Type = NetEventType.HeroHit, Id = 1, Dmg = 14, Other = 300 },
            new NetEvent { Type = NetEventType.SkillCast, Id = 1, Step = SkillCastCode.Pack(6, 4), X = 7, Y = 8, Facing = 1, Other = 65001 },
            new NetEvent { Type = NetEventType.HeroDied, Id = 1, X = 5, Y = 6 },
            new NetEvent { Type = NetEventType.HeroRespawned, Id = 1, X = 5, Y = 6, Other = 2 },
            new NetEvent { Type = NetEventType.ExpGain, Value = 123456, Step = 2 },
            new NetEvent { Type = NetEventType.LevelUp, Id = 1, Step = 30 },
            new NetEvent { Type = NetEventType.PotionUsed, Id = 1, Step = 1 },
            new NetEvent { Type = NetEventType.AppearanceChanged, Id = 1, Look = new NetAppearance { WeaponTier = 7, Flags = 1, PetId = 1, HairStyle = 2, HairColor = 3, OutfitColor = 5, Headgear = 1, FaceStyle = 3, EyeColor = 6, MountId = 7 } },
            new NetEvent { Type = NetEventType.Toast, Text = "Inventory full", Value = 0xFF8855FF },
            new NetEvent { Type = NetEventType.BossSpawned, Id = 400 },
            new NetEvent { Type = NetEventType.BossDied, Id = 400 },
            new NetEvent { Type = NetEventType.TurretShot, Id = 500, Other = 301, X = -12, Y = 345 },
            new NetEvent { Type = NetEventType.WantedSkillTelegraph, Id = 600, Step = 3, X = 111, Y = -222, Angle = 64, Value = 4294960000 },
            new NetEvent { Type = NetEventType.MonsterShot, Id = 700, X = 3210, Y = -456, Angle = 200 },
        };
        var w = new NetDataWriter();
        int written = NetMessageWriter.EventBatch(w, 5000, events, 0);
        Assert.Equal(events.Count, written);
        var got = new List<NetEvent>(); uint t;
        Assert.True(NetMessageReader.TryEventBatch(Reader(w, NetOp.EventBatch), out t, got));
        Assert.Equal(5000u, t); Assert.Equal(events.Count, got.Count);
        for (int i = 0; i < events.Count; i++) { Assert.Equal(events[i].Type, got[i].Type); Assert.Equal(events[i].Id, got[i].Id); }
        Assert.Equal(2, got[7].Other); Assert.Equal(5, got[7].X); Assert.Equal(6, got[7].Y); // HeroRespawned carries the reviving ally (protocol 43)
        Assert.Equal(65000, got[3].Dmg); Assert.Equal(-30, got[3].KnockX); Assert.Equal(127, got[3].KnockY);
        Assert.Equal(123456u, got[8].Value); Assert.Equal("Inventory full", got[12].Text); Assert.Equal(0xFF8855FFu, got[12].Value);
        Assert.Equal(7, got[11].Look.WeaponTier); Assert.Equal(1, got[11].Look.PetId); Assert.Equal(2, got[11].Look.HairStyle); Assert.Equal(3, got[11].Look.HairColor); Assert.Equal(5, got[11].Look.OutfitColor); Assert.Equal(1, got[11].Look.Headgear); Assert.Equal(3, got[11].Look.FaceStyle); Assert.Equal(6, got[11].Look.EyeColor); Assert.Equal(7, got[11].Look.MountId);
        Assert.Equal(6, SkillCastCode.Index(got[5].Step)); Assert.Equal(4, SkillCastCode.Rank(got[5].Step)); Assert.Equal(65001, got[5].Other); Assert.Equal(1, got[5].Facing);
        NetEvent monsterShot = got[got.Count - 1];
        Assert.Equal(700, monsterShot.Id); Assert.Equal(3210, monsterShot.X); Assert.Equal(-456, monsterShot.Y); Assert.Equal(200, monsterShot.Angle);
        NetEvent shot = got[got.Count - 3];
        Assert.Equal(500, shot.Id); Assert.Equal(301, shot.Other); Assert.Equal(-12, shot.X); Assert.Equal(345, shot.Y);
        NetEvent telegraph = got[got.Count - 2];
        Assert.Equal(600, telegraph.Id); Assert.Equal(3, telegraph.Step); Assert.Equal(111, telegraph.X); Assert.Equal(-222, telegraph.Y);
        Assert.Equal(64, telegraph.Angle); Assert.Equal(4294960000u, telegraph.Value);
    }

    [Fact]
    public void EventBatchSplitsAtSixtyFourAndRejectsUnknownTypes()
    {
        var events = new List<NetEvent>();
        for (int i = 0; i < 100; i++) events.Add(new NetEvent { Type = NetEventType.BossDied, Id = (ushort)i });
        var w = new NetDataWriter();
        Assert.Equal(64, NetMessageWriter.EventBatch(w, 1, events, 0));
        Assert.Equal(36, NetMessageWriter.EventBatch(w, 1, events, 64));
        w.Reset(); w.Put(NetOp.EventBatch); w.Put(1u); w.Put((byte)1); w.Put((byte)200);
        var got = new List<NetEvent>(); uint t;
        Assert.False(NetMessageReader.TryEventBatch(Reader(w, NetOp.EventBatch), out t, got));
    }

    [Fact]
    public void GarbageNeverThrows()
    {
        var rng = new System.Random(7);
        var buf = new InputFrame[3];
        for (int i = 0; i < 2000; i++)
        {
            var data = new byte[rng.Next(0, 40)]; rng.NextBytes(data);
            var r = new NetDataReader(); r.SetSource(data);
            HelloMsg h; SpawnMsg s; WelcomeMsg wm; ZoneChangedMsg zc; SelfStateMsg sm; byte e; ushort a; int n; uint t; var snap = new SnapshotMsg();
            NetMessageReader.TryHello(r, out h); r.SetPosition(0);
            SpawnMsg.TryRead(r, out s); r.SetPosition(0);
            NetMessageReader.TryWelcome(r, out wm); r.SetPosition(0);
            NetMessageReader.TryZoneChanged(r, out zc); r.SetPosition(0);
            NetMessageReader.TrySelfState(r, out sm); r.SetPosition(0);
            NetMessageReader.TryInput(r, out e, out a, buf, out n); r.SetPosition(0);
            NetMessageReader.TryEventBatch(r, out t, new List<NetEvent>()); r.SetPosition(0);
            SnapshotPacker.TryRead(r, snap, new SnapshotRing(), new SnapshotLookup());
        }
    }
}
