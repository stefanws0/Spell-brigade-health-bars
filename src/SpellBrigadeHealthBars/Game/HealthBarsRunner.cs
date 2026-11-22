namespace SpellBrigadeHealthBars.Game;

using System;
using UnityEngine;

/// <summary>
/// The mod's only injected MonoBehaviour (IL2CPP needs the IntPtr constructor). Lives on BepInEx's persistent
/// manager object, so it survives scene changes. Field-free on purpose: all state is in the static classes it calls.
/// </summary>
public class HealthBarsRunner : MonoBehaviour
{
    public HealthBarsRunner(IntPtr ptr) : base(ptr)
    {
    }

    public void Update()
    {
        var now = Time.unscaledTime;
        try
        {
            EnemyWatcher.Update(now);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("watcher", ex, now);
        }

        try
        {
            BarOverlay.Render(EnemyWatcher.Tracked, now);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("overlay", ex, now);
        }

        try
        {
            TestHotkeys.Update();
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("hotkeys", ex, now);
        }
    }

    /// <summary>Marks a normal quit, so the next start can tell a crash from a clean exit.</summary>
    public void OnApplicationQuit() => ModLog.Step(ModLog.CleanExit);
}
