namespace SpellBrigadeHealthBars;

using BepInEx.Configuration;

/// <summary>BepInEx/config/com.stefanws0.spellbrigadehealthbars.cfg</summary>
internal static class ModConfig
{
    public static ConfigEntry<bool> Enabled = null!;
    public static ConfigEntry<float> BarWidth = null!;
    public static ConfigEntry<float> BarHeight = null!;
    public static ConfigEntry<float> HeightOffset = null!;
    public static ConfigEntry<string> ExtraTypes = null!;
    public static ConfigEntry<float> ScanInterval = null!;
    public static ConfigEntry<bool> LogEnemyTypes = null!;
    public static ConfigEntry<bool> TestHotkeys = null!;
    public static ConfigEntry<bool> GameStyle = null!;
    public static ConfigEntry<bool> LogBarArt = null!;
    public static ConfigEntry<bool> DamageTrail = null!;

    public static void Init(ConfigFile cfg)
    {
        Enabled = cfg.Bind("General", "Enabled", true,
            "Show a health bar above each mini-boss once it has taken damage. Can be switched off while playing.");
        BarWidth = cfg.Bind("Bar", "Width", 100f,
            new ConfigDescription("Bar width in pixels on a 1080p screen (scales with screen height).",
                new AcceptableValueRange<float>(20f, 400f)));
        BarHeight = cfg.Bind("Bar", "Height", 16f,
            new ConfigDescription("Bar height in pixels on a 1080p screen (scales with screen height).",
                new AcceptableValueRange<float>(2f, 40f)));
        HeightOffset = cfg.Bind("Bar", "HeightOffset", 0.5f,
            new ConfigDescription("How far above the monster's head the bar floats, in world units.",
                new AcceptableValueRange<float>(-5f, 10f)));
        ExtraTypes = cfg.Bind("General", "ExtraTypes", "",
            "Extra enemy types that also get a bar, comma-separated (for example: Snake, Exploder). " +
            "Turn on Debug.LogEnemyTypes to see the type names in BepInEx/SpellBrigadeHealthBars.log. " +
            "Read when a run starts.");
        ScanInterval = cfg.Bind("General", "ScanInterval", 0.25f,
            new ConfigDescription("Seconds between looking for new mini-bosses.",
                new AcceptableValueRange<float>(0.05f, 2f)));
        LogEnemyTypes = cfg.Bind("Debug", "LogEnemyTypes", false,
            "Write one line per enemy type the first time it is seen in a run: its type name and whether it gets a bar.");
        GameStyle = cfg.Bind("Bar", "GameStyle", true,
            "Draw the bars in the look of the game's own health bar (border, rounding, colours). Bar.Width and Bar.Height set the " +
            "size. Off: a plain dark bar with a red fill.");
        DamageTrail = cfg.Bind("Bar", "DamageTrail", true,
            "Each hit leaves a pale piece on the bar that drains away a moment later, so you see how much the hit took.");
        LogBarArt = cfg.Bind("Debug", "LogBarArt", false,
            "Write the images of the game's own health bars (sizes, colours, sprites) to the log once per session.");
        TestHotkeys = cfg.Bind("Debug", "TestHotkeys", false,
            "For testing, as host inside a run: Ctrl+B spawns one of the run's elite enemies.");
    }
}
