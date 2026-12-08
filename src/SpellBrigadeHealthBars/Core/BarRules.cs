namespace SpellBrigadeHealthBars.Core;

/// <summary>When a bar shows, how full it is, and where it may be drawn. Pure maths, no Unity.</summary>
public static class BarRules
{
    /// <summary>The canvas is laid out as if the screen were this many pixels high.</summary>
    public const float ReferenceHeight = 1080f;

    /// <summary>
    /// A bar appears on the first damage and then stays (even if the monster is healed back to full) until it dies.
    /// </summary>
    public static bool ShouldShow(float current, float max, bool wasShown)
    {
        if (!(max > 0f) || !(current > 0f)) return false;
        return wasShown || current < max;
    }

    /// <summary>Health as a fraction 0..1. Anything unreadable counts as empty.</summary>
    public static float Fill(float current, float max)
    {
        if (!(max > 0f) || float.IsNaN(current)) return 0f;
        var f = current / max;
        if (f < 0f) return 0f;
        return f > 1f ? 1f : f;
    }

    /// <summary>True when a screen point (pixels, z = distance in front of the camera) is visible.</summary>
    public static bool OnScreen(float x, float y, float z, float screenWidth, float screenHeight) =>
        z > 0f && x >= 0f && x <= screenWidth && y >= 0f && y <= screenHeight;

    /// <summary>Multiply a pixel coordinate by this to get canvas units.</summary>
    public static float CanvasScale(float screenHeight) =>
        screenHeight > 0f ? ReferenceHeight / screenHeight : 1f;

    /// <summary>How long the pale "damage just taken" piece stands still before it starts to shrink.</summary>
    public const float TrailHoldSeconds = 0.3f;

    /// <summary>How fast the pale piece shrinks after the hold, in bar lengths per second.</summary>
    public const float TrailSpeed = 0.9f;

    /// <summary>
    /// The pale trail behind the fill: where it ends this frame. It never is behind the fill (a heal pulls it along),
    /// stands still while <paramref name="holdLeft"/> is above zero and then shrinks towards the fill.
    /// </summary>
    public static float Trail(float trail, float fill, float holdLeft, float dt)
    {
        if (float.IsNaN(trail) || trail < fill) return fill;
        if (holdLeft > 0f || !(dt > 0f)) return trail > 1f ? 1f : trail;
        var next = trail - TrailSpeed * dt;
        return next < fill ? fill : next;
    }

    /// <summary>How long a new bar's arrival punch lasts.</summary>
    public const float PopSeconds = 0.2f;

    /// <summary>Size factor of a bar that appeared <paramref name="age"/> seconds ago: 1.35 at first, easing to 1.</summary>
    public static float Pop(float age)
    {
        if (!(age >= 0f) || age >= PopSeconds) return 1f;
        var u = 1f - age / PopSeconds;
        return 1f + 0.35f * u * u;
    }
}
