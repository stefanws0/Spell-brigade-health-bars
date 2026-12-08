namespace SpellBrigadeHealthBars.Game;

using System;
using System.Collections;
using SpellBrigadeHealthBars.Core;
using UnityEngine;

/// <summary>
/// Hands-free check with the Test Kit (soft dependency, by reflection): spawns a mini-boss, hits it, and looks at its
/// bar and the pale damage trail up close. Only runs in an armed self-test session.
/// </summary>
internal static class KitSelfTest
{
    private const string Mod = "HealthBars";
    private static readonly Type? Api = Type.GetType("SpellBrigadeTestKit.SelfTestApi, SpellBrigadeTestKit");

    public static void Register()
    {
        try
        {
            Api?.GetMethod("AddStep")?.Invoke(null, new object[] { Mod, "mini-boss bar and damage trail", 790, (Func<IEnumerator>)BarAndTrail });
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Self-test: couldn't register with the Test Kit ({ex.GetType().Name}: {ex.Message}).");
        }
    }

    private static object? Call(string name, params object[] args)
    {
        try
        {
            return Api?.GetMethod(name)?.Invoke(null, args);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Self-test: {name} failed ({ex.GetType().Name}: {ex.Message}).");
            return null;
        }
    }

    private static void Capture(string label) => Call("Capture", Mod, label);
    private static bool Check(bool ok, string what) => Call("Check", Mod, ok, what) is true;
    private static void Mark(string text) => Call("Mark", Mod, text);

    private static TrackedEnemy? Living()
    {
        foreach (var t in EnemyWatcher.Tracked)
            if (t.Enemy != null && t.Enemy.isActiveAndEnabled && t.Health != null && t.Health.CurrentHealth > 0f)
                return t;
        return null;
    }

    private static IEnumerator BarAndTrail()
    {
        Call("ClearEnemies");
        yield return 0.5f;
        TestHotkeys.SpawnElite();
        float until = Time.realtimeSinceStartup + 8f;
        yield return (Func<bool>)(() => Living() != null || Time.realtimeSinceStartup > until);
        var t = Living();
        if (!Check(t != null, "a spawned mini-boss is being followed")) yield break;
        yield return 0.7f; // past the spawn grace
        Call("CloseUpFollow", t!.Enemy.transform, 11f);

        var net = Unity.Netcode.NetworkManager.Singleton;
        ulong me = net != null ? net.LocalClientId : 0UL;
        var hit = new PlayerSpellDamageInfo(me, SpellType.Orb);
        float max = t.Health.MaxHealth;

        // a first small hit makes the bar appear
        hit.Damage = max * 0.05f;
        t.Health.TakeDamage(max * 0.05f, hit, false);
        float appear = Time.realtimeSinceStartup + 2f;
        yield return (Func<bool>)(() => t.Shown || Time.realtimeSinceStartup > appear);
        Capture("bar-pop");
        yield return 0.6f;
        Check(t.Shown && BarOverlay.BarsDrawn > 0, $"the bar appears after the first hit ({BarOverlay.BarsDrawn} drawn, game look: {BarOverlay.GameStyleInUse})");
        yield return 1.5f; // any trail from other damage has drained
        BarOverlay.ResetWidestTrail();
        float before = BarRules.Fill(t.Health.CurrentHealth, t.Health.MaxHealth);

        // one big hit: a quarter of the bar
        hit.Damage = max * 0.25f;
        t.Health.TakeDamage(max * 0.25f, hit, false);
        yield return 0.12f;
        Capture("trail-just-hit");
        float after = BarRules.Fill(t.Health.CurrentHealth, t.Health.MaxHealth);
        Mark($"big hit: fill {before:0.00} -> {after:0.00}, trail at {t.Trail:0.00}, widest trail piece {BarOverlay.WidestTrail:0.00}");
        Check(after < before - 0.05f, "the big hit took a visible piece of the bar");
        Check(BarOverlay.WidestTrail > 0.05f, $"the hit left a pale trail piece ({BarOverlay.WidestTrail:0.00} of the bar)");
        yield return 0.35f;
        Capture("trail-draining");
        yield return 1.2f;
        float now2 = BarRules.Fill(t.Health.CurrentHealth, t.Health.MaxHealth);
        Check(t.Trail <= now2 + 0.01f, $"the trail drained away (trail {t.Trail:0.00}, fill {now2:0.00})");
        Capture("trail-gone");
        Call("CloseUpOff");
        Call("ClearEnemies");
    }
}
