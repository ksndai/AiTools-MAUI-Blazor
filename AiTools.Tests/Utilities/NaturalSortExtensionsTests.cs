namespace AiTools.Tests.Utilities;

public class NaturalSortExtensionsTests
{
    private sealed record ModelEntry(string Group, string? Name);

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("plain-text", "plain-text")]
    [InlineData("item2", "item0000000002")]
    [InlineData("v1.2.10", "v0000000001.0000000002.0000000010")]
    [InlineData("1234567890", "1234567890")]
    [InlineData("12345678901", "12345678901")]
    public void GetNaturalSortKey_PadsNumbersToTenDigits(string? input, string expected)
    {
        Assert.Equal(expected, NaturalSortExtensions.GetNaturalSortKey(input));
    }

    [Fact]
    public void OrderByNatural_SortsNumericSegmentsByValue_AndIgnoresCase()
    {
        var items = new[]
        {
            "gemini-10.0-pro",
            "Gemini-2.5-flash",
            "gemini-1.5-pro",
            "gemini-2.0-flash"
        };

        var sorted = items.OrderByNatural(x => x).ToList();

        Assert.Equal(
            ["gemini-1.5-pro", "gemini-2.0-flash", "Gemini-2.5-flash", "gemini-10.0-pro"],
            sorted);
    }

    [Fact]
    public void OrderByNatural_PlacesNullAndEmptyValuesFirst()
    {
        var items = new string?[] { "item10", null, "item2", "" };

        var sorted = items.OrderByNatural(x => x).ToList();

        Assert.Equal(4, sorted.Count);
        Assert.True(string.IsNullOrEmpty(sorted[0]));
        Assert.True(string.IsNullOrEmpty(sorted[1]));
        Assert.Equal("item2", sorted[2]);
        Assert.Equal("item10", sorted[3]);
    }

    [Fact]
    public void ThenByNatural_SortsSecondaryKeyNaturallyWithinPrimaryGroups()
    {
        var entries = new[]
        {
            new ModelEntry("B", "voice-10"),
            new ModelEntry("A", "voice-12"),
            new ModelEntry("A", "voice-2"),
            new ModelEntry("B", "voice-2"),
            new ModelEntry("A", "voice-1")
        };

        var sorted = entries
            .OrderBy(e => e.Group, StringComparer.Ordinal)
            .ThenByNatural(e => e.Name)
            .ToList();

        Assert.Equal(
            [
                new ModelEntry("A", "voice-1"),
                new ModelEntry("A", "voice-2"),
                new ModelEntry("A", "voice-12"),
                new ModelEntry("B", "voice-2"),
                new ModelEntry("B", "voice-10")
            ],
            sorted);
    }
}
