namespace SpellBrigadeHealthBars.Game;

using System;
using System.Collections.Generic;
using SpellBrigadeHealthBars.Core;
using UnityEngine;

/// <summary>One mini-boss the mod is following.</summary>
internal sealed class TrackedEnemy
{
    public Enemy Enemy = null!;
    public EnemyHealthContainer Health = null!;

    /// <summary>How far the monster's top is above its feet, in world units.</summary>
    public float Height;

    /// <summary>True once the bar has appeared; from then on it stays until the monster dies.</summary>
    public bool Shown;

    /// <summary>When the overlay first saw this monster alive (unscaled time), 0 = not yet.</summary>
    public float Since;

    /// <summary>The fill last drawn (0..1), -1 = bar not drawn yet.</summary>
    public float LastFill = -1f;

    /// <summary>Where the pale damage trail ends (0..1), and until when it stands still (unscaled time).</summary>
    public float Trail = -1f;
    public float TrailHoldUntil;

    /// <summary>When the bar appeared (unscaled time), for its arrival punch.</summary>
    public float ShownAt;
}

/// <summary>
/// Follows the current run and, every <see cref="ModConfig.ScanInterval"/> seconds, lists the live mini-bosses.
/// Patch-free: it only reads the game's fields. All state is static and is forgotten when the run ends.
/// </summary>
internal static class EnemyWatcher
{
    private const float DefaultHeight = 2f;

    private static readonly Dictionary<int, TrackedEnemy> ById = new();
    private static readonly HashSet<int> Seen = new();
    private static readonly List<int> Gone = new();
    private static readonly HashSet<int> EliteTypes = new();
    private static readonly Dictionary<int, bool> TypeVerdict = new();
    private static HashSet<string> _extraNames = new(StringComparer.OrdinalIgnoreCase);
    private static IntPtr _runPtr;
    private static float _nextScan;

    /// <summary>The mini-bosses alive right now. Refreshed by <see cref="Update"/>.</summary>
    public static readonly List<TrackedEnemy> Tracked = new();

    /// <summary>Called every frame by <see cref="HealthBarsRunner"/>.</summary>
    public static void Update(float now)
    {
        if (!ModConfig.Enabled.Value)
        {
            EndRun();
            return;
        }

        var rm = RunManager.Instance;
        if (rm == null)
        {
            EndRun();
            return;
        }

        if (rm.Pointer != _runPtr) StartRun(rm);
        if (now < _nextScan) return;
        _nextScan = now + ModConfig.ScanInterval.Value;
        Scan();
    }

    private static void EndRun()
    {
        if (_runPtr == IntPtr.Zero && ById.Count == 0) return;
        _runPtr = IntPtr.Zero;
        ById.Clear();
        Tracked.Clear();
        EliteTypes.Clear();
        TypeVerdict.Clear();
        _nextScan = 0f;
    }

    private static void StartRun(RunManager rm)
    {
        EndRun();
        _runPtr = rm.Pointer;
        AddElites(rm.Configuration);
        AddElites(rm.verdantMeadowsConfiguration);
        AddElites(rm.frozenAncientsConfiguration);
        AddElites(rm.pyrestormPitConfiguration);
        AddElites(rm.astralPlanesConfiguration);
        AddElites(rm.swampConfiguration);
        _extraNames = ExtraTypesParser.Parse(ModConfig.ExtraTypes.Value);
        foreach (var name in _extraNames)
        {
            if (!Enum.TryParse<EnemyType>(name, true, out _))
                ModLog.Warn($"General.ExtraTypes: '{name}' is not an enemy type the game knows; it is ignored.");
        }

        ModLog.Info($"Run started: {EliteTypes.Count} elite enemy types, {_extraNames.Count} extra types from the config.");
    }

    private static void AddElites(RunConfiguration? cfg)
    {
        try
        {
            if (cfg == null) return;
            var elites = cfg.EliteEnemies;
            if (elites == null) return;
            for (int i = 0; i < elites.Count; i++)
            {
                var e = elites[i];
                if (e == null) continue;
                AddWeighted(e.weightedEnemies);
                AddWeighted(e.weightedEnemiesAfterFirstCycle); // Endless: elites that only join after the first cycle
            }
        }
        catch (Exception ex)
        {
            ModLog.WarnOnce("elites", $"Could not read the run's elite enemy types: {ex.Message}");
        }
    }

    private static void AddWeighted(Il2CppSystem.Collections.Generic.List<EliteEnemyConfiguration.WeightedEnemy>? weighted)
    {
        if (weighted == null) return;
        for (int j = 0; j < weighted.Count; j++)
        {
            var w = weighted[j];
            if (w != null) EliteTypes.Add((int)w.Enemy);
        }
    }

    private static void Scan()
    {
        var all = Enemy.AllEnemies;
        if (all == null) return;
        Seen.Clear();
        for (int i = 0; i < all.Count; i++)
        {
            var e = all[i];
            if (e == null || !e.isActiveAndEnabled) continue;
            int id = e.GetInstanceID();
            if (ById.ContainsKey(id))
            {
                Seen.Add(id);
                continue;
            }

            try
            {
                var tracked = TryTrack(e);
                if (tracked == null) continue;
                ById[id] = tracked;
                Seen.Add(id);
            }
            catch (Exception ex)
            {
                ModLog.WarnOnce("track", $"Could not read an enemy: {ex.Message}");
            }
        }

        Gone.Clear();
        foreach (var id in ById.Keys)
        {
            if (!Seen.Contains(id)) Gone.Add(id);
        }

        for (int i = 0; i < Gone.Count; i++) ById.Remove(Gone[i]);

        Tracked.Clear();
        foreach (var t in ById.Values) Tracked.Add(t);
    }

    /// <summary>A <see cref="TrackedEnemy"/> if this enemy is a mini-boss with readable health, else null.</summary>
    private static TrackedEnemy? TryTrack(Enemy e)
    {
        var type = e.EnemyType;
        int key = (int)type;
        if (TypeVerdict.TryGetValue(key, out var known) && !known) return null;

        var health = e.GetComponent<EnemyHealthContainer>() ?? e.GetComponentInChildren<EnemyHealthContainer>();
        if (health == null) return null;

        if (!TypeVerdict.ContainsKey(key))
        {
            var name = type.ToString();
            known = MiniBossRule.Qualifies(key, name, health.isBoss, EliteTypes, _extraNames);
            TypeVerdict[key] = known;
            if (ModConfig.LogEnemyTypes.Value)
                ModLog.Info($"Enemy type {name}: max health {health.MaxHealth:0.#}{(health.isBoss ? ", end boss" : "")} -> {(known ? "gets a bar" : "no bar")}.");
            if (!known) return null;
        }

        return new TrackedEnemy { Enemy = e, Health = health, Height = HeightOf(e) };
    }

    /// <summary>Top of the monster's skinned mesh above its feet, kept between 1 and 8 world units.</summary>
    private static float HeightOf(Enemy e)
    {
        try
        {
            var renderers = e.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (renderers == null) return DefaultHeight;
            float feet = e.transform.position.y;
            float top = 0f;
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                float h = r.bounds.max.y - feet;
                if (h > top) top = h;
            }

            return top > 0f ? Mathf.Clamp(top, 1f, 8f) : DefaultHeight;
        }
        catch (Exception ex)
        {
            ModLog.WarnOnce("height", $"Could not measure an enemy's height: {ex.Message}");
            return DefaultHeight;
        }
    }
}
