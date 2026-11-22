using SpellBrigadeHealthBars.Core;
using Xunit;

public class ExtraTypesParserTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(" , ; ,")]
    public void Nothing_useful_gives_an_empty_set(string? text) =>
        Assert.Empty(ExtraTypesParser.Parse(text));

    [Fact]
    public void Splits_on_commas_and_semicolons_and_trims()
    {
        var set = ExtraTypesParser.Parse(" Snake, Exploder ;Kraken ");
        Assert.Equal(3, set.Count);
        Assert.Contains("Snake", set);
        Assert.Contains("Exploder", set);
        Assert.Contains("Kraken", set);
    }

    [Fact]
    public void Lookup_ignores_case_and_duplicates_collapse()
    {
        var set = ExtraTypesParser.Parse("snake,SNAKE");
        Assert.Single(set);
        Assert.Contains("Snake", set);
    }
}
