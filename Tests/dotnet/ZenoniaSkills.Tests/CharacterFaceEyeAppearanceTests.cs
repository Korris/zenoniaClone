using System;
using Xunit;
using ZenoniaProto.Rpg;

// Paper Doll V3 (29/11): the creation screen also picks the face (eyes + brows + mouth set) and the eye colour. They go into the new
// character (ForNewCharacter / RandomNew), on the wire (FromWire face / eye bytes, protocol 39) and in InvOp.Appearance (ToOpText 5 fields).
public class CharacterFaceEyeAppearanceTests
{
    [Fact]
    public void ForNewCharacterKeepsFaceAndEyeColour()
    {
        CharacterAppearanceData a = CharacterAppearanceData.ForNewCharacter("warrior", 1, 3, 0, 4, 6);
        Assert.NotNull(a);
        Assert.True(a.stored);
        Assert.Equal(4, a.faceStyle);
        Assert.Equal(6, a.eyeColorIndex);
        Assert.Equal(0, CharacterAppearanceData.ForNewCharacter("warrior", 1, 3, 0).faceStyle); // the old overload: default face
        Assert.Equal(-1, CharacterAppearanceData.ForNewCharacter("warrior", 1, 3, 0).eyeColorIndex);
    }

    [Theory]
    [InlineData(-1, -1)]
    [InlineData(256, -1)]
    [InlineData(0, -2)]
    [InlineData(0, 255)]
    public void ForNewCharacterRefusesBadFaceOrEye(int face, int eye)
    {
        Assert.Null(CharacterAppearanceData.ForNewCharacter("warrior", 0, 0, 0, face, eye));
    }

    [Fact]
    public void RandomNewStaysInsideTheFaceAndEyeCounts()
    {
        var rng = new Random(7);
        bool sawFace = false, sawEye = false;
        for (int i = 0; i < 400; i++)
        {
            CharacterAppearanceData a = CharacterAppearanceData.RandomNew("warrior", 2, 7, 8, rng);
            Assert.InRange(a.faceStyle, 0, 6);
            Assert.InRange(a.eyeColorIndex, 0, 7);
            sawFace |= a.faceStyle == 6;
            sawEye |= a.eyeColorIndex == 7;
        }
        Assert.True(sawFace && sawEye);
        CharacterAppearanceData none = CharacterAppearanceData.RandomNew("wizard", 1, 0, 0, rng); // a class without face layers
        Assert.Equal(0, none.faceStyle);
        Assert.Equal(-1, none.eyeColorIndex);
    }

    [Fact]
    public void RandomNewWithoutFacesRollsTheSameLooksAsBefore()
    {
        CharacterAppearanceData a = CharacterAppearanceData.RandomNew("cleric", 3, new Random(11));
        CharacterAppearanceData b = CharacterAppearanceData.RandomNew("cleric", 3, 1, 0, new Random(11));
        Assert.True(a.SameLook(b));
    }

    [Fact]
    public void WireCarriesFaceAndEyeColour()
    {
        CharacterAppearanceData a = CharacterAppearanceData.FromWire("warrior", 1, 2, 255, 0, 5, 3);
        Assert.Equal(5, a.faceStyle);
        Assert.Equal(3, a.eyeColorIndex);
        Assert.True(a.stored);
        CharacterAppearanceData own = CharacterAppearanceData.FromWire("warrior", 0, 255, 255, 0, 0, CharacterAppearanceData.WireNone);
        Assert.Equal(-1, own.eyeColorIndex);
        Assert.False(own.stored); // nothing chosen at all
        Assert.True(CharacterAppearanceData.FromWire("warrior", 0, 255, 255, 0, 2, CharacterAppearanceData.WireNone).stored); // a face alone counts
        Assert.Equal(CharacterAppearanceData.WireNone, CharacterAppearanceData.ColorToWire(-1));
    }

    [Fact]
    public void OpTextCarriesFaceAndEyeOnlyWhenChosen()
    {
        Assert.Equal("1,3,0", CharacterAppearanceData.ForNewCharacter("warrior", 1, 3, 0).ToOpText()); // an older server reads it
        Assert.Equal("1,3,0,4,-1", CharacterAppearanceData.ForNewCharacter("warrior", 1, 3, 0, 4, -1).ToOpText());
        Assert.Equal("1,3,0,0,2", CharacterAppearanceData.ForNewCharacter("warrior", 1, 3, 0, 0, 2).ToOpText());
    }

    [Fact]
    public void OpTextParsesFiveFieldsAndThreeKeepTheFace()
    {
        CharacterAppearanceData cur = CharacterAppearanceData.ForNewCharacter("warrior", 0, 1, 1, 3, 5);
        cur.equippedHeadgearId = 9;
        CharacterAppearanceData next;
        Assert.True(CharacterAppearanceData.TryApplyOpText("1,2,0,6,7", cur, out next));
        Assert.Equal(6, next.faceStyle);
        Assert.Equal(7, next.eyeColorIndex);
        Assert.Equal(9, next.equippedHeadgearId); // never from the client
        Assert.True(CharacterAppearanceData.TryApplyOpText("1,2,0", cur, out next));
        Assert.Equal(3, next.faceStyle); // 3 fields: face and eye colour kept
        Assert.Equal(5, next.eyeColorIndex);
        Assert.True(CharacterAppearanceData.TryApplyOpText("255,-1,-1,255,-1", cur, out next));
        Assert.False(CharacterAppearanceData.TryApplyOpText("1,2,0,6", cur, out next));      // 4 fields
        Assert.False(CharacterAppearanceData.TryApplyOpText("1,2,0,256,0", cur, out next));  // face above one byte
        Assert.False(CharacterAppearanceData.TryApplyOpText("1,2,0,0,255", cur, out next));  // 255 is the wire's "own colour"
        Assert.False(CharacterAppearanceData.TryApplyOpText("1,2,0,0,-2", cur, out next));
        Assert.False(CharacterAppearanceData.TryApplyOpText("1,2,0,x,0", cur, out next));
    }

    [Fact]
    public void SanitizeKeepsFaceAndEyeColour()
    {
        CharacterAppearanceData a = CharacterAppearanceData.Sanitize(CharacterAppearanceData.ForNewCharacter("warrior", 0, 1, 1, 2, 4), "warrior");
        Assert.Equal(2, a.faceStyle);
        Assert.Equal(4, a.eyeColorIndex);
    }
}
