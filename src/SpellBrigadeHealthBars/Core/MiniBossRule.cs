namespace SpellBrigadeHealthBars.Core;

using System;
using System.Collections.Generic;

/// <summary>
/// Which enemy types get a health bar: the run's elite types, the Hydra's healers, the Hoarder, anything whose type
/// name starts with "Elite", plus the names listed in the config. End bosses never do: the game gives them a bar.
/// </summary>
public static class MiniBossRule
{
    public static bool Qualifies(int typeId, string typeName, bool isBoss, ISet<int> eliteTypes, ISet<string> extraNames)
    {
        if (isBoss) return false;
        return eliteTypes.Contains(typeId)
               || typeName == "HydraHealer"
               || typeName == "Hoarder"
               || typeName.StartsWith("Elite", StringComparison.Ordinal)
               || extraNames.Contains(typeName);
    }
}
