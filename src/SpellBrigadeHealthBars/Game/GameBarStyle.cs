namespace SpellBrigadeHealthBars.Game;

using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UObject = UnityEngine.Object;

/// <summary>
/// The game's own player health bar (the slider of <c>PlayerHealthDisplay</c>), used as the template for the
/// mini-boss bars so they get the game's border, rounding and colours. Read-only towards the game: the mod only
/// copies the slider object and changes the copy.
/// </summary>
internal static class GameBarStyle
{
    private const float RetrySeconds = 2f;

    private static Slider? _template;
    private static float _nextTry;
    private static bool _described;

    /// <summary>True once the game's health bar is on screen to copy from. Looks again every 2 s until then.</summary>
    public static bool TryFind(float now)
    {
        if (_template != null) return true;
        if (now < _nextTry) return false;
        _nextTry = now + RetrySeconds;
        try
        {
            ModLog.StepOnce("style", "GameBarStyle: first PlayerHealthDisplay lookup");
            var display = UObject.FindObjectOfType<PlayerHealthDisplay>();
            if (display == null) return false;
            var slider = display.bar;
            if (slider == null) return false;
            _template = slider;
            if (ModConfig.LogBarArt.Value && !_described)
            {
                _described = true;
                Describe("Player health bar", slider.transform);
                DescribeBossBar();
            }

            return true;
        }
        catch (Exception ex)
        {
            ModLog.WarnOnce("style", $"Could not find the game's health bar; using the plain look. {ex.Message}");
            return false;
        }
    }

    /// <summary>A stripped copy of the game's bar under <paramref name="parent"/>, or null if it is gone.</summary>
    public static Slider? Clone(Transform parent)
    {
        if (_template == null) return null;
        try
        {
            // Copied under a switched-off holder, so nothing on the copy wakes up before it is stripped: the player's
            // bar carries game scripts (the Frenzy marker) that throw when they wake outside the game's own setup.
            if (_holder == null)
            {
                _holder = new GameObject("SpellBrigadeHealthBars.CopyHolder");
                _holder.SetActive(false);
                UObject.DontDestroyOnLoad(_holder);
            }

            var go = UObject.Instantiate(_template.gameObject, _holder.transform, false);
            go.name = "Bar";
            var slider = go.GetComponent<Slider>();
            if (slider == null)
            {
                UObject.DestroyImmediate(go);
                return null;
            }

            // Keep only the bar's own two parts. Anything else on the player's bar (text, corner pieces, things other
            // mods hang on it) does not belong above a monster.
            Prune(go.transform, "");
            StripScripts(go);
            go.transform.SetParent(parent, false);

            slider.interactable = false;
            slider.transition = Selectable.Transition.None;

            // The copy must only draw: no animation, no text, no mouse blocking.
            var animators = go.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++) animators[i].enabled = false;
            var texts = go.GetComponentsInChildren<TMPro.TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++) texts[i].gameObject.SetActive(false);
            var graphics = go.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++) graphics[i].raycastTarget = false;
            return slider;
        }
        catch (Exception ex)
        {
            ModLog.WarnOnce("clone", $"Could not copy the game's health bar; using the plain look. {ex.Message}");
            _template = null;
            return null;
        }
    }

    private static GameObject? _holder;

    /// <summary>Removes every script on the copy that is not Unity's own (UI, text, animation): game and mod scripts.</summary>
    private static void StripScripts(GameObject go)
    {
        var scripts = go.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < scripts.Length; i++)
        {
            var script = scripts[i];
            if (script == null) continue;
            string ns = script.GetIl2CppType().Namespace ?? "";
            if (ns.StartsWith("UnityEngine", StringComparison.Ordinal) || ns.StartsWith("TMPro", StringComparison.Ordinal)) continue;
            UObject.DestroyImmediate(script);
        }
    }

    /// <summary>The game's own parts of the bar, as paths below the slider. Everything else is removed from a copy.</summary>
    private static readonly System.Collections.Generic.HashSet<string> OwnParts = new()
    {
        "Background", "Fill Area", "Fill Area/Fill", "Fill Area/Fill/L", "Fill Area/Fill/R",
    };

    /// <summary>
    /// Removes everything below <paramref name="parent"/> that is not one of the bar's own parts: text, corner
    /// pieces, and whatever other mods hang on the player's bar (at any depth).
    /// </summary>
    private static void Prune(Transform parent, string parentPath)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var child = parent.GetChild(i);
            var path = parentPath.Length == 0 ? child.name : parentPath + "/" + child.name;
            if (OwnParts.Contains(path))
            {
                Prune(child, path);
                continue;
            }

            UObject.DestroyImmediate(child.gameObject); // at once: a delayed destroy would still let it wake
        }
    }

    private static void DescribeBossBar()
    {
        try
        {
            var panels = Resources.FindObjectsOfTypeAll<ObjectiveDetailPanel_BossHealth>();
            if (panels == null || panels.Length == 0)
            {
                ModLog.Info("Bar art: no boss health panel loaded.");
                return;
            }

            Describe("Boss health panel", panels[0].transform);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Bar art: could not read the boss health panel. {ex.Message}");
        }
    }

    /// <summary>Writes every image under <paramref name="root"/> to the log: size, colour, sprite and material.</summary>
    private static void Describe(string title, Transform root)
    {
        var sb = new StringBuilder();
        var rootRect = root.GetComponent<RectTransform>();
        sb.Append($"Bar art: {title} '{root.name}'");
        if (rootRect != null) sb.Append($" size={rootRect.rect.width:0.#}x{rootRect.rect.height:0.#}");
        var images = root.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            var img = images[i];
            var rt = img.rectTransform;
            var c = img.color;
            var sprite = img.sprite;
            var mat = img.material;
            sb.Append($"\n  {PathFrom(root, img.transform)}: active={img.gameObject.activeSelf} enabled={img.enabled} " +
                      $"size={rt.rect.width:0.#}x{rt.rect.height:0.#} type={img.type} fill={img.fillMethod}/{img.fillAmount:0.##} " +
                      $"color=({c.r:0.##},{c.g:0.##},{c.b:0.##},{c.a:0.##}) " +
                      $"sprite={(sprite == null ? "none" : $"'{sprite.name}' {sprite.rect.width:0}x{sprite.rect.height:0} border=({sprite.border.x:0},{sprite.border.y:0},{sprite.border.z:0},{sprite.border.w:0})")} " +
                      $"material={(mat == null ? "none" : $"'{mat.name}'")}");
        }

        ModLog.Info(sb.ToString());
    }

    private static string PathFrom(Transform root, Transform t)
    {
        var path = t.name;
        var p = t.parent;
        while (p != null && p.Pointer != root.Pointer)
        {
            path = p.name + "/" + path;
            p = p.parent;
        }

        return path;
    }
}
