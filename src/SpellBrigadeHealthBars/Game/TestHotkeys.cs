namespace SpellBrigadeHealthBars.Game;

using UnityEngine.InputSystem;
using UObject = UnityEngine.Object;

/// <summary>
/// Test hotkey (config <c>Debug.TestHotkeys</c>), read every frame: Ctrl+B spawns one of the run's elite enemies
/// through the game's own <c>RunManager.SpawnEliteEnemy</c> (game 1.3+: elite configurations are weighted pools, and
/// <c>EnemySpawner.SpawnEliteEnemy</c> now also wants the prefab). Each press takes the next elite in the run's list.
/// Host only, and only inside a run.
/// </summary>
internal static class TestHotkeys
{
    private static bool _keyboardRead;
    private static int _next;

    public static void Update()
    {
        if (!ModConfig.TestHotkeys.Value) return;
        var first = !_keyboardRead;
        _keyboardRead = true; // before the read, so a throwing read can't write this breadcrumb every frame
        if (first) ModLog.Step("first Keyboard.current read");
        var keyboard = Keyboard.current;
        if (first) ModLog.Step("first Keyboard.current read done");
        if (keyboard == null) return;
        if (!keyboard.leftCtrlKey.isPressed && !keyboard.rightCtrlKey.isPressed) return;
        if (keyboard.bKey.wasPressedThisFrame) SpawnElite();
    }

    internal static void SpawnElite()
    {
        var rm = RunManager.Instance;
        if (rm == null)
        {
            ModLog.Info("Ctrl+B: not in a run.");
            return;
        }

        ModLog.StepOnce("spawner", "first Ctrl+B: finding EnemySpawner");
        var spawner = UObject.FindObjectOfType<EnemySpawner>();
        if (spawner == null)
        {
            ModLog.Info("Ctrl+B: the run has no enemy spawner yet.");
            return;
        }

        var net = Unity.Netcode.NetworkManager.Singleton;
        if (net == null || !net.IsServer)
        {
            ModLog.Info("Ctrl+B: only the host can spawn enemies.");
            return;
        }

        var elites = ElitesOf(rm.Configuration) ?? ElitesOf(rm.verdantMeadowsConfiguration)
            ?? ElitesOf(rm.frozenAncientsConfiguration) ?? ElitesOf(rm.pyrestormPitConfiguration)
            ?? ElitesOf(rm.astralPlanesConfiguration) ?? ElitesOf(rm.swampConfiguration);
        if (elites == null)
        {
            ModLog.Info("Ctrl+B: this run lists no elite enemies.");
            return;
        }

        int index = _next++ % elites.Count;
        var elite = elites[index];
        if (elite == null)
        {
            ModLog.Info($"Ctrl+B: elite {index + 1} of {elites.Count} is empty; press again for the next one.");
            return;
        }

        ModLog.Step("Ctrl+B: RunManager.SpawnEliteEnemy");
        rm.SpawnEliteEnemy(elite);
        ModLog.Step("Ctrl+B: SpawnEliteEnemy done");
        ModLog.Info($"Ctrl+B: spawned elite {index + 1} of {elites.Count}.");
    }

    private static Il2CppSystem.Collections.Generic.List<EliteEnemyConfiguration>? ElitesOf(RunConfiguration? cfg)
    {
        if (cfg == null) return null;
        var elites = cfg.EliteEnemies;
        return elites != null && elites.Count > 0 ? elites : null;
    }
}
