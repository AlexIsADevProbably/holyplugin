using System.Collections.Generic;
using System.Linq;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using MapGeneration;
using Mayhem.Utilities;
using MEC;
using UnityEngine;
using Utils.NonAllocLINQ;

namespace Mayhem.CustomItems;

// I stole this from somebody on GitHub. I forgot where.

/// <summary>
/// Manages custom items.
/// </summary>
public static class CustomItemHandler
{
    internal static readonly Dictionary<ushort, CustomItem> SpawnedItems = [];
    private static readonly Dictionary<ushort, float> PendingCustomSpawnSerials = [];
    private const float CustomSpawnGraceSeconds = 2f;

    private static readonly List<CustomItem> CustomItems = [];
    private static readonly ItemType[] ReserveAmmoTypes =
    {
        ItemType.Ammo9x19,
        ItemType.Ammo12gauge,
        ItemType.Ammo44cal,
        ItemType.Ammo556x45,
        ItemType.Ammo762x39
    };

    /// <summary>
    /// Registers a custom item, enabling the use in game. 
    /// </summary>
    /// <param name="item">The item to register</param>
    public static void RegisterCustomItem(CustomItem item)
    {
        if (CustomItems.AddIfNotContains(item))
        {
            item.SubscribeEvents();
        }
    }

    /// <summary>
    /// Unregisters a custom item, preventing the use in game.
    /// Any items that are already granted will stay in the inventory, but no longer detected as the custom item. 
    /// </summary>
    /// <param name="item">The item to unregister</param>
    public static void UnregisterCustomItem(CustomItem item)
    {
        CustomItems.Remove(item);
        item.UnsubscribeEvents();
    }

    /// <summary>
    /// Get the custom item class for a given item.
    /// </summary>
    /// <param name="item">The item to get the custom item for</param>
    /// <returns>The custom item or null</returns>
    public static CustomItem GetCustomForItem(Item item) => GetCustomForItem(item.Serial);

    public static IReadOnlyList<CustomItem> RegisteredItems => CustomItems;

    public static bool TryGetCustomItem(string idOrName, out CustomItem customItem)
    {
        customItem = CustomItems.FirstOrDefault(item =>
            string.Equals(item.Id, idOrName, System.StringComparison.OrdinalIgnoreCase) ||
            string.Equals(item.Name, idOrName, System.StringComparison.OrdinalIgnoreCase) ||
            string.Equals(item.Name.Replace(" ", ""), idOrName.Replace(" ", ""), System.StringComparison.OrdinalIgnoreCase));

        return customItem != null;
    }

    /// <summary>
    /// Get the custom item class for a given item serial.
    /// </summary>
    /// <param name="serial">The serial of the item to get the custom item for</param>
    /// <returns>The custom item or null</returns>
    public static CustomItem GetCustomForItem(ushort serial)
    {
        if (!SpawnedItems.TryGetValue(serial, out var value))
            return null;

        if (!TryGetLiveItemType(serial, out ItemType liveType))
            return value;

        if (liveType != value.VisualType)
        {
            SpawnedItems.Remove(serial);
            return null;
        }

        return value;
    }

    internal static void MarkPendingCustomSpawn(ushort serial)
    {
        PendingCustomSpawnSerials[serial] = Time.time + CustomSpawnGraceSeconds;
    }

    private static bool TryGetLiveItemType(ushort serial, out ItemType itemType)
    {
        Item heldItem = Player.List
            .SelectMany(player => player.Items)
            .FirstOrDefault(item => item.Serial == serial);

        if (heldItem != null)
        {
            itemType = heldItem.Type;
            return true;
        }

        Pickup pickup = Pickup.Get(serial);
        if (pickup != null)
        {
            itemType = pickup.Type;
            return true;
        }

        itemType = ItemType.None;
        return false;
    }

    internal static void RegisterEvents()
    {
        ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
        ServerEvents.RoundStarted += OnRoundStart;
        ServerEvents.ItemSpawned += OnItemSpawned;
        ServerEvents.PickupDestroyed += OnPickupDestroyed;
        PlayerEvents.UsedItem += OnUsedItem;
        PlayerEvents.UsingItem += OnUsingItem;
        PlayerEvents.CancelledUsingItem += OnCancelUse;
        PlayerEvents.ChangedItem += OnEquip;
        PlayerEvents.PickedUpItem += OnPickup;
        PlayerEvents.PickedUpArmor += OnArmorPickup;
        PlayerEvents.Dying += OnPlayerDying;
        PlayerEvents.DroppingAmmo += OnDroppingAmmo;
        PlayerEvents.DroppedItem += OnDroppedItem;
    }

    internal static void UnregisterEvents()
    {
        ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
        ServerEvents.RoundStarted -= OnRoundStart;
        ServerEvents.ItemSpawned -= OnItemSpawned;
        ServerEvents.PickupDestroyed -= OnPickupDestroyed;
        PlayerEvents.UsedItem -= OnUsedItem;
        PlayerEvents.UsingItem -= OnUsingItem;
        PlayerEvents.CancelledUsingItem -= OnCancelUse;
        PlayerEvents.ChangedItem -= OnEquip;
        PlayerEvents.PickedUpItem -= OnPickup;
        PlayerEvents.PickedUpArmor -= OnArmorPickup;
        PlayerEvents.Dying -= OnPlayerDying;
        PlayerEvents.DroppingAmmo -= OnDroppingAmmo;
        PlayerEvents.DroppedItem -= OnDroppedItem;
    }

    private static void OnWaitingForPlayers()
    {
        SpawnedItems.Clear();
        PendingCustomSpawnSerials.Clear();
    }

    private static void OnItemSpawned(ItemSpawnedEventArgs ev)
    {
        if (ev.Pickup == null)
            return;

        PrunePendingCustomSpawns();

        if (PendingCustomSpawnSerials.ContainsKey(ev.Pickup.Serial))
            return;

        if (SpawnedItems.TryGetValue(ev.Pickup.Serial, out CustomItem customItem) && customItem.VisualType == ev.Pickup.Type)
            return;

        SpawnedItems.Remove(ev.Pickup.Serial);
    }

    private static void OnPickupDestroyed(PickupDestroyedEventArgs ev)
    {
        if (ev.Pickup == null)
            return;

        ushort serial = ev.Pickup.Serial;
        PendingCustomSpawnSerials.Remove(serial);
        Timing.CallDelayed(0.35f, () =>
        {
            if (!TryGetLiveItemType(serial, out _))
                SpawnedItems.Remove(serial);
        });
    }

    private static void PrunePendingCustomSpawns()
    {
        foreach (ushort serial in PendingCustomSpawnSerials
                     .Where(entry => Time.time > entry.Value)
                     .Select(entry => entry.Key)
                     .ToList())
        {
            PendingCustomSpawnSerials.Remove(serial);
        }
    }

    // God knows how this works. Not me.
private static void OnRoundStart()
    {
        SpawnedItems.Clear();
        PendingCustomSpawnSerials.Clear();

        var validRooms = Room.List
            .Where(r =>
                r.Zone == FacilityZone.LightContainment ||
                r.Zone == FacilityZone.HeavyContainment ||
                r.Zone == FacilityZone.Entrance ||
                r.Zone == FacilityZone.Surface)
            .Where(RoomBlacklist.IsAllowed)
            .ToList(); 

        foreach (var room in validRooms)
        {
            var itemWeights = new Dictionary<CustomItem, int>(); 
            int totalWeight = 0; 

            foreach (var item in CustomItems) 
            {
                int weight = 0; 

                switch (item.Rarity) 
                {
                    case ItemRarity.Common: 
                        weight = room.Zone == FacilityZone.LightContainment ? 40 : (room.Zone == FacilityZone.HeavyContainment ? 20 : 10);
                        break;
                    case ItemRarity.Uncommon: 
                        weight = room.Zone == FacilityZone.LightContainment ? 15 : (room.Zone == FacilityZone.HeavyContainment ? 15 : 5);
                        break;
                    case ItemRarity.Rare: 
                        weight = room.Zone == FacilityZone.HeavyContainment ? 15 : (room.Zone == FacilityZone.LightContainment ? 2 : 1);
                        break;
                    case ItemRarity.Legendary: 
                        weight = room.Zone == FacilityZone.HeavyContainment ? 3 : 1;
                        break;
                }

                if (weight > 0) 
                {
                    itemWeights[item] = weight; 
                    totalWeight += weight; 
                }
            }
            
            if (totalWeight <= 0) continue; 

            int roll = Random.Range(0, totalWeight); 
            CustomItem selectedItem = null; 

            foreach (var kvp in itemWeights) 
            {
                if (roll < kvp.Value) 
                {
                    selectedItem = kvp.Key; 
                    break; 
                }
                roll -= kvp.Value; 
            }

            if (selectedItem != null) 
            {
                // Determine how many to spawn based on rarity
                int spawnCount = 1;
                switch (selectedItem.Rarity)
                {
                    case ItemRarity.Common:
                        spawnCount = 7;
                        break;
                    case ItemRarity.Uncommon:
                        spawnCount = 5;
                        break;
                    case ItemRarity.Rare:
                        spawnCount = 5;
                        break;
                    case ItemRarity.Legendary:
                        spawnCount = 1;
                        break;
                }
                
                for (int i = 0; i < spawnCount; i++)
                {
                    float offsetX = Random.Range(-1.5f, 1.5f); 
                    float offsetZ = Random.Range(-1.5f, 1.5f); 
                    
                    Vector3 spawnPos = room.Position + new Vector3(offsetX, 1.25f, offsetZ); 
                    selectedItem.SpawnItem(spawnPos); 
                }
            }
        }
    }

    private static void OnUsedItem(PlayerUsedItemEventArgs ev)
    {
        if (SpawnedItems.TryGetValue(ev.UsableItem.Serial, out var customItem))
        {
            customItem.OnUsedItem(ev.Player, ev.UsableItem);
        }
    }

    private static void OnUsingItem(PlayerUsingItemEventArgs ev)
    {
        if (!ev.IsAllowed)
        {
            return;
        }

        if (SpawnedItems.TryGetValue(ev.UsableItem.Serial, out var customItem))
        {
            ev.IsAllowed = customItem.OnUsingItem(ev.Player, ev.UsableItem);
        }
    }

    private static void OnCancelUse(PlayerCancelledUsingItemEventArgs ev)
    {
        if (SpawnedItems.TryGetValue(ev.UsableItem.Serial, out var customItem))
        {
            customItem.OnCancelUse(ev.Player, ev.UsableItem);
        }
    }

    private static void OnEquip(PlayerChangedItemEventArgs ev)
    {
        if (ev.NewItem == null)
        {
            return;
        }

        if (SpawnedItems.TryGetValue(ev.NewItem.Serial, out var customItem))
        {
            customItem.EquipHint(ev.Player);
        }
    }

    private static void OnPickup(PlayerPickedUpItemEventArgs ev)
    {
        HandlePickup(ev.Player, ev.Item);
    }

    private static void OnArmorPickup(PlayerPickedUpArmorEventArgs ev)
    {
        HandlePickup(ev.Player, ev.BodyArmorItem);
    }

    private static void OnDroppingAmmo(PlayerDroppingAmmoEventArgs ev)
    {
        ev.IsAllowed = false;
    }

    private static void OnDroppedItem(PlayerDroppedItemEventArgs ev)
    {
        if (IsReserveAmmo(ev.Pickup.Type))
            ev.Pickup.Destroy();
    }

    private static void OnPlayerDying(PlayerDyingEventArgs ev)
    {
        foreach (ItemType ammoType in ReserveAmmoTypes)
            ev.Player.SetAmmo(ammoType, 0);

        foreach (Item item in ev.Player.Items.ToList())
        {
            if (!SpawnedItems.ContainsKey(item.Serial))
                ev.Player.RemoveItem(item);
        }
    }

    private static bool IsReserveAmmo(ItemType itemType)
    {
        return ReserveAmmoTypes.Contains(itemType);
    }

    private static void HandlePickup(Player player, Item item)
    {
        if (SpawnedItems.TryGetValue(item.Serial, out var customItem))
        {
            customItem.OnPickup(player, item);
            customItem.PickupHint(player);
        }
    }
}
