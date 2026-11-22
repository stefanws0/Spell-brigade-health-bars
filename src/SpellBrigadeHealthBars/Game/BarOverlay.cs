namespace SpellBrigadeHealthBars.Game;

using System;
using System.Collections.Generic;
using SpellBrigadeHealthBars.Core;
using UnityEngine;
using UnityEngine.UI;
using UObject = UnityEngine.Object;

/// <summary>
/// The mod's own screen-space canvas with one small bar per damaged mini-boss. Bars are pooled: bar k is simply the
/// k-th visible mini-boss this frame, so nothing is created or destroyed while fighting.
/// </summary>
internal static class BarOverlay
{
    private const int UiLayer = 5;
    private const float Border = 1f;
    private const float SpawnGraceSeconds = 0.5f;
    // Below the game's own HUD canvases, so menus and the HUD draw over the bars.
    private const int SortingOrder = -10;

    private static readonly Color BackColor = new(0.06f, 0.06f, 0.07f, 0.85f);
    private static readonly Color FillColor = new(0.86f, 0.16f, 0.16f, 1f);

    private sealed class Bar
    {
        public GameObject Root = null!;
        public RectTransform Rect = null!;
        public RectTransform Fill = null!;
        public bool Active;
    }

    private static readonly List<Bar> Pool = new();
    private static GameObject? _root;

    /// <summary>Called every frame by <see cref="HealthBarsRunner"/>, after <see cref="EnemyWatcher.Update"/>.</summary>
    public static void Render(List<TrackedEnemy> tracked, float now)
    {
        int used = 0;
        var cam = tracked.Count > 0 ? Camera.main : null;
        if (cam != null)
        {
            EnsureCanvas();
            float sw = Screen.width, sh = Screen.height;
            float scale = BarRules.CanvasScale(sh);
            float w = ModConfig.BarWidth.Value, h = ModConfig.BarHeight.Value, lift = ModConfig.HeightOffset.Value;
            for (int i = 0; i < tracked.Count; i++)
            {
                var t = tracked[i];
                try
                {
                    if (t.Enemy == null || !t.Enemy.isActiveAndEnabled || t.Health == null)
                    {
                        // Dead or back in the game's object pool: a reused object must start without a bar.
                        t.Shown = false;
                        t.Since = 0f;
                        continue;
                    }

                    if (t.Since <= 0f) t.Since = now;
                    float current = t.Health.CurrentHealth, max = t.Health.MaxHealth;
                    if (!BarRules.ShouldShow(current, max, t.Shown))
                    {
                        if (!(current > 0f)) t.Shown = false;
                        continue;
                    }

                    // Just spawned: current and max health can arrive a moment apart, which looks like damage.
                    if (!t.Shown && now - t.Since < SpawnGraceSeconds) continue;
                    t.Shown = true;

                    var world = t.Enemy.transform.position + Vector3.up * (t.Height + lift);
                    var s = cam.WorldToScreenPoint(world);
                    if (!BarRules.OnScreen(s.x, s.y, s.z, sw, sh)) continue;

                    var bar = BarAt(used++);
                    bar.Rect.sizeDelta = new Vector2(w + 2f * Border, h + 2f * Border);
                    bar.Rect.anchoredPosition = new Vector2(s.x * scale, s.y * scale);
                    bar.Fill.anchorMax = new Vector2(BarRules.Fill(current, max), 1f);
                    if (!bar.Active)
                    {
                        bar.Root.SetActive(true);
                        bar.Active = true;
                    }
                }
                catch (Exception ex)
                {
                    ModLog.ErrorThrottled("bar", ex, now);
                }
            }
        }

        for (int i = used; i < Pool.Count; i++)
        {
            var bar = Pool[i];
            if (!bar.Active) continue;
            bar.Active = false;
            if (bar.Root != null) bar.Root.SetActive(false);
        }
    }

    private static void EnsureCanvas()
    {
        if (_root != null) return;
        ModLog.Step("BarOverlay: creating the canvas");
        Pool.Clear();
        _root = new GameObject("SpellBrigadeHealthBars");
        _root.layer = UiLayer;
        UObject.DontDestroyOnLoad(_root);
        var canvas = _root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        var scaler = _root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, BarRules.ReferenceHeight);
        scaler.matchWidthOrHeight = 1f;
        ModLog.Step("BarOverlay: canvas created");
    }

    private static Bar BarAt(int index)
    {
        while (Pool.Count <= index) Pool.Add(NewBar());
        return Pool[index];
    }

    /// <summary>
    /// Dark backing rectangle, positioned from the canvas's bottom-left corner with its bottom-centre on the point;
    /// inside it a track inset by the border; inside that the red fill, whose right anchor is the health fraction.
    /// </summary>
    private static Bar NewBar()
    {
        var back = NewImage("Bar", _root!.transform, BackColor);
        var rect = back.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0f);

        var track = NewRect("Track", rect);
        track.anchorMin = Vector2.zero;
        track.anchorMax = Vector2.one;
        track.offsetMin = new Vector2(Border, Border);
        track.offsetMax = new Vector2(-Border, -Border);

        var fill = NewImage("Fill", track, FillColor).rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;

        back.gameObject.SetActive(false);
        return new Bar { Root = back.gameObject, Rect = rect, Fill = fill };
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.layer = UiLayer;
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    private static Image NewImage(string name, Transform parent, Color color)
    {
        var img = NewRect(name, parent).gameObject.AddComponent<Image>();
        img.raycastTarget = false;
        img.color = color;
        return img;
    }
}
