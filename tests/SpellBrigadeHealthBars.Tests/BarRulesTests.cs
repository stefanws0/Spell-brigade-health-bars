using SpellBrigadeHealthBars.Core;
using Xunit;

public class BarRulesTests
{
    [Fact]
    public void Full_health_is_hidden_until_first_damage() =>
        Assert.False(BarRules.ShouldShow(100f, 100f, wasShown: false));

    [Fact]
    public void Damaged_is_shown() =>
        Assert.True(BarRules.ShouldShow(99f, 100f, wasShown: false));

    [Fact]
    public void Healed_back_to_full_stays_shown() =>
        Assert.True(BarRules.ShouldShow(100f, 100f, wasShown: true));

    [Theory]
    [InlineData(0f)]
    [InlineData(-5f)]
    public void Dead_is_hidden_even_if_it_was_shown(float current) =>
        Assert.False(BarRules.ShouldShow(current, 100f, wasShown: true));

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void Bad_max_is_hidden(float max) =>
        Assert.False(BarRules.ShouldShow(50f, max, wasShown: true));

    [Theory]
    [InlineData(50f, 100f, 0.5f)]
    [InlineData(100f, 100f, 1f)]
    [InlineData(150f, 100f, 1f)]
    [InlineData(-10f, 100f, 0f)]
    [InlineData(50f, 0f, 0f)]
    [InlineData(float.NaN, 100f, 0f)]
    public void Fill_is_the_clamped_fraction(float current, float max, float expected) =>
        Assert.Equal(expected, BarRules.Fill(current, max), 3);

    [Theory]
    [InlineData(960f, 540f, 10f, true)]    // middle of the screen, in front
    [InlineData(960f, 540f, -1f, false)]   // behind the camera
    [InlineData(-1f, 540f, 10f, false)]    // left of the screen
    [InlineData(1921f, 540f, 10f, false)]  // right of the screen
    [InlineData(960f, 1081f, 10f, false)]  // above the screen
    [InlineData(960f, -1f, 10f, false)]    // below the screen
    public void OnScreen_needs_in_front_and_inside(float x, float y, float z, bool expected) =>
        Assert.Equal(expected, BarRules.OnScreen(x, y, z, 1920f, 1080f));

    [Theory]
    [InlineData(1080f, 1f)]
    [InlineData(2160f, 0.5f)]
    [InlineData(720f, 1.5f)]
    [InlineData(0f, 1f)]
    public void CanvasScale_maps_pixels_to_a_1080_high_canvas(float screenHeight, float expected) =>
        Assert.Equal(expected, BarRules.CanvasScale(screenHeight), 3);

    [Fact]
    public void Trail_stands_still_during_the_hold_then_drains_to_the_fill()
    {
        Assert.Equal(0.8f, BarRules.Trail(0.8f, 0.5f, 0.2f, 0.1f));
        Assert.Equal(0.8f - BarRules.TrailSpeed * 0.1f, BarRules.Trail(0.8f, 0.5f, 0f, 0.1f), 4);
        Assert.Equal(0.5f, BarRules.Trail(0.52f, 0.5f, 0f, 0.1f));
    }

    [Fact]
    public void Trail_never_lags_behind_a_heal_and_starts_at_the_fill()
    {
        Assert.Equal(0.7f, BarRules.Trail(0.4f, 0.7f, 1f, 0.1f));
        Assert.Equal(0.6f, BarRules.Trail(float.NaN, 0.6f, 0f, 0.1f));
    }

    [Fact]
    public void Pop_starts_big_and_settles_at_one()
    {
        Assert.Equal(1.35f, BarRules.Pop(0f), 3);
        Assert.True(BarRules.Pop(0.1f) > 1f && BarRules.Pop(0.1f) < 1.35f);
        Assert.Equal(1f, BarRules.Pop(BarRules.PopSeconds));
        Assert.Equal(1f, BarRules.Pop(5f));
    }
}
