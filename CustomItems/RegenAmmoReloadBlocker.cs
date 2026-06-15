using System.Collections.Generic;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;

namespace Mayhem.CustomItems;

public static class RegenAmmoReloadBlocker
{
    private static readonly HashSet<string> RegenAmmoItemIds = new()
    {
        "ByeByeMachine",
        "Hellfire",
        "Minigun",
        "Peacemaker",
        "RollingThunder",
    };

    public static void Register()
    {
        PlayerEvents.ReloadingWeapon += OnReloadingWeapon;
    }

    public static void Unregister()
    {
        PlayerEvents.ReloadingWeapon -= OnReloadingWeapon;
    }

    private static void OnReloadingWeapon(PlayerReloadingWeaponEventArgs ev)
    {
        CustomItem customItem = CustomItemHandler.GetCustomForItem(ev.FirearmItem.Serial);
        if (customItem != null && RegenAmmoItemIds.Contains(customItem.Id))
            ev.IsAllowed = false;
    }
}
