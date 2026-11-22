namespace SpellBrigadeHealthBars.Core;

using System;
using System.Collections.Generic;

/// <summary>Turns the ExtraTypes config text ("Snake, Exploder") into a case-insensitive set of type names.</summary>
public static class ExtraTypesParser
{
    private static readonly char[] Separators = { ',', ';' };

    public static HashSet<string> Parse(string? text)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(text)) return set;
        foreach (var part in text.Split(Separators))
        {
            var name = part.Trim();
            if (name.Length > 0) set.Add(name);
        }

        return set;
    }
}
