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
///
/// Look: with <c>Bar.GameStyle</c> on, each bar is a copy of the game's own player health bar (see
/// <see cref="GameBarStyle"/>), scaled down. Until that bar exists, or with the option off, a plain bar is drawn.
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

        /// <summary>Plain bar: the red fill, whose right anchor is the health fraction.</summary>
        public RectTransform? Fill;

        /// <summary>Game-style bar: the copied slider, its height before scaling, and the fill's right end piece.</summary>
        public Slider? Slider;
        public float NativeHeight;
        public GameObject? RightCap;
        public bool Active;
    }

    private static readonly List<Bar> Pool = new();
    private static GameObject? _root;
    private static bool _poolIsGameStyle;

    /// <summary>Called every frame by <see cref="HealthBarsRunner"/>, after <see cref="EnemyWatcher.Update"/>.</summary>
    public static void Render(List<TrackedEnemy> tracked, float now)
    {
        int used = 0;
        var cam = tracked.Count > 0 ? Camera.main : null;
        if (cam != null)
        {
            EnsureCanvas();
            bool gameStyle = ModConfig.GameStyle.Value && GameBarStyle.TryFind(now);
            if (gameStyle != _poolIsGameStyle) ClearPool(gameStyle);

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
                    float fill = BarRules.Fill(current, max);
                    bar.Rect.anchoredPosition = new Vector2(s.x * scale, s.y * scale);
                    if (bar.Slider != null)
                    {
                        // The game's bar art is 59 px high with stretchable middle: keep that height, set the width
                        // that gives the wanted shape, then shrink the whole thing to the wanted height.
                        float k = bar.NativeHeight > 0f ? h / bar.NativeHeight : 1f;
                        bar.Rect.sizeDelta = new Vector2(w / k, bar.NativeHeight);
                        bar.Rect.localScale = new Vector3(k, k, 1f);
                        bar.Slider.normalizedValue = fill;
                        // The fill's rounded right end only fits when the bar is full.
                        bool full = fill >= 0.999f;
                        if (bar.RightCap != null && bar.RightCap.activeSelf != full) bar.RightCap.SetActive(full);
                    }
                    else if (bar.Fill != null)
                    {
                        bar.Rect.sizeDelta = new Vector2(w + 2f * Border, h + 2f * Border);
                        bar.Fill.anchorMax = new Vector2(fill, 1f);
                    }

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
        _poolIsGameStyle = false;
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

    /// <summary>Throws the pooled bars away so the next ones are built in the other look.</summary>
    private static void ClearPool(bool gameStyle)
    {
        for (int i = 0; i < Pool.Count; i++)
        {
            if (Pool[i].Root != null) UObject.Destroy(Pool[i].Root);
        }

        Pool.Clear();
        _poolIsGameStyle = gameStyle;
        ModLog.Info(gameStyle ? "Bars now use the game's own health bar look." : "Bars now use the plain look.");
    }

    private static Bar BarAt(int index)
    {
        while (Pool.Count <= index) Pool.Add(_poolIsGameStyle ? NewGameBar() ?? NewPlainBar() : NewPlainBar());
        return Pool[index];
    }

    /// <summary>A copy of the game's player health bar, positioned by its bottom-centre.</summary>
    private static Bar? NewGameBar()
    {
        var slider = GameBarStyle.Clone(_root!.transform);
        if (slider == null) return null;
        var rect = slider.GetComponent<RectTransform>();
        float nativeHeight = rect.rect.height;
        if (!(nativeHeight > 0f)) nativeHeight = 59f;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0f);
        var cap = rect.Find("Fill Area/Fill/R");
        slider.gameObject.SetActive(false);
        return new Bar
        {
            Root = slider.gameObject, Rect = rect, Slider = slider, NativeHeight = nativeHeight,
            RightCap = cap != null ? cap.gameObject : null,
        };
    }

    /// <summary>
    /// Dark backing rectangle, positioned from the canvas's bottom-left corner with its bottom-centre on the point;
    /// inside it a track inset by the border; inside that the red fill, whose right anchor is the health fraction.
    /// </summary>
    private static Bar NewPlainBar()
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
