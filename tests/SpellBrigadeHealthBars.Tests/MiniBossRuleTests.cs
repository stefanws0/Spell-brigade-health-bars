using SpellBrigadeHealthBars.Core;
using Xunit;

public class MiniBossRuleTests
{
    private static readonly HashSet<int> Elites = new() { 7, 9 };
    private static readonly HashSet<string> NoExtras = new(StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Run_elite_type_qualifies() =>
        Assert.True(MiniBossRule.Qualifies(7, "Brute", isBoss: false, Elites, NoExtras));

    [Theory]
    [InlineData("HydraHealer")]
    [InlineData("Hoarder")]
    [InlineData("EliteSkeleton")]
    public void Named_specials_qualify(string name) =>
        Assert.True(MiniBossRule.Qualifies(1, name, isBoss: false, Elites, NoExtras));

    [Fact]
    public void Ordinary_enemy_does_not_qualify() =>
        Assert.False(MiniBossRule.Qualifies(1, "Skeleton", isBoss: false, Elites, NoExtras));

    [Fact]
    public void Name_merely_containing_elite_does_not_qualify() =>
        Assert.False(MiniBossRule.Qualifies(1, "SkeletonElite", isBoss: false, Elites, NoExtras));

    [Theory]
    [InlineData(7, "Brute")]
    [InlineData(1, "HydraHealer")]
    [InlineData(1, "Snake")]
    public void End_boss_never_qualifies(int typeId, string name)
    {
        var extras = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Snake" };
        Assert.False(MiniBossRule.Qualifies(typeId, name, isBoss: true, Elites, extras));
    }

    [Fact]
    public void Extra_type_from_config_qualifies_ignoring_case()
    {
        var extras = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "snake" };
        Assert.True(MiniBossRule.Qualifies(1, "Snake", isBoss: false, Elites, extras));
    }
}
