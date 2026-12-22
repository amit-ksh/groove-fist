using RoninRumble.Combos;
using Xunit;

namespace RoninRumble.Tests;

public sealed class ComboUnlocksTests
{
    [Theory]
    [InlineData("tap,chord", ComboUnlocks.Tap | ComboUnlocks.Chord)]
    [InlineData(" Hold , Mash ", ComboUnlocks.Hold | ComboUnlocks.Mash)]
    [InlineData("reverse|mirror|decoy", ComboUnlocks.Reverse | ComboUnlocks.Mirror | ComboUnlocks.Decoy)]
    public void ParseReadsCaseInsensitiveNamesAndDelimiters(string value, ComboUnlocks expected)
    {
        Assert.Equal(expected, ComboUnlockParser.Parse(value));
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("tap,unknown")]
    [InlineData("")]
    public void ParseRejectsUnknownOrEmptyValues(string value)
    {
        Assert.Throws<System.ArgumentException>(() => ComboUnlockParser.Parse(value));
    }
}