namespace SpellBrigadeHealthBars;

using BepInEx;
using BepInEx.Unity.IL2CPP;
using SpellBrigadeHealthBars.Game;

/// <summary>BepInEx entry point: config and the per-frame runner. No Harmony patches in this mod.</summary>
[BepInPlugin(Guid, Name, Version)]
[BepInDependency("com.stefanws0.spellbrigadetestkit", BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BasePlugin
{
    public const string Guid = "com.stefanws0.spellbrigadehealthbars";
    public const string Name = "SpellBrigadeHealthBars";
    public const string Version = "0.1.3";

    public override void Load()
    {
        ModLog.Init(Log);
        ModLog.Step("Load: config");
        ModConfig.Init(Config);
        ModLog.Step("Load: registering HealthBarsRunner");
        AddComponent<HealthBarsRunner>();
        KitSelfTest.Register();
        ModLog.Step("Load: done");
        var off = ModConfig.Enabled.Value ? "" : " (General.Enabled is off: no bars are drawn)";
        ModLog.Info($"{Name} {Version} loaded{off}.");
    }
}
