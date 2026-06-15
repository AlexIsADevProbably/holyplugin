using System;
using System.Linq;
using CustomPlayerEffects;

namespace Mayhem.Utilities;

internal static class RandomEffectUtility
{
    internal static bool IsSafeRandomEffect(StatusEffectBase effect)
    {
        string name = effect.GetType().Name;

        if (name == "SpawnProtected" ||
            name == "PitDeath" ||
            name == "DamageReduction" ||
            name == "BodyshotReduction" ||
            name == "Invisible" ||
            name == "Ghostly" ||
            name == "TemporaryBypass" ||
            name == "Scanned" ||
            name == "FocusedVision" ||
            name == "SoundtrackMute" ||
            name == "InsufficientLighting" ||
            name == "SprintDisablerEffect" ||
            name == "StaminaUsageDisablerEffect")
        {
            return false;
        }

        string[] deniedNameParts =
        {
            "resurrect", "1507", "1509", "death", "bypass", "holiday", "danger"
        };

        if (deniedNameParts.Any(part => name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0))
            return false;

        return !effect.GetType()
            .GetInterfaces()
            .Any(type =>
                type.Name == "IDamageModifierEffect" ||
                type.Name == "IFriendlyFireModifier" ||
                type.Name == "ISpectatorDataPlayerEffect" ||
                type.Name == "IHolidayEffect");
    }
}
