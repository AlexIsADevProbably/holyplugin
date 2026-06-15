using System.Collections.Generic;
using System.Linq;
using HintServiceMeow.Core.Utilities;
using HintServiceMeow.Core.Enum;
using HintServiceMeow.Core.Extension;
using HintServiceMeow.Core.Models.Hints;
using HintServiceMeow.UI.Utilities;
using LabApi.Features.Wrappers;
using UnityEngine;
using Hint = HintServiceMeow.Core.Models.Hints.Hint;
using InventorySystem;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Modules;
using Mayhem.Spawnpoints;
using LabApi.Features.Wrappers;
using MEC;
using UnityEngine;
using FirearmPickup = LabApi.Features.Wrappers.FirearmPickup;
using Logger = LabApi.Features.Console.Logger;

namespace Mayhem.CustomItems;

/// <summary>
/// Represents an item with custom functionality.
/// </summary>

public enum ItemRarity
{
    Common,     // Spawns frequently
    Uncommon,   // Spawns a few times
    Rare,       // Spawns maybe once per round
    Legendary,  // Has a small % chance to spawn at all
    None        // Use this if you only want to grant an item via commands/events
}

public abstract class CustomItem
{
    
    
    /// <summary>
    /// The unique ID of the item.
    /// </summary>
    public abstract string Id { get; }
    /// <summary>
    /// The rarity level of the item, determining its spawn chance and volume.
    /// </summary>
    public abstract ItemRarity Rarity { get; }
    /// <summary>
    /// The name of the item displayed to the user.
    /// </summary>
    public abstract string Name { get; }

    /// <summary>
    /// The description of the item displayed to the user.
    /// </summary>
    public abstract string Description { get; }

    /// <summary>
    /// The type that is actually used for the item.
    /// </summary>
    public abstract ItemType VisualType { get; }

    /// <summary>
    /// The information to determine where the item should be spawned.
    /// </summary>
    public abstract SpawnLocation SpawnLocation { get; }
    
    
    /// <summary>
    /// Spawn the item as a pickup on the given location.
    /// </summary>
    /// <param name="position">Location to spawn the item at</param>
    /// <returns>The spawned pickup</returns>
    public Pickup SpawnItem(Vector3 position)
    {
        var pickup = Pickup.Create(VisualType, position);

        CustomItemHandler.MarkPendingCustomSpawn(pickup.Serial);
        pickup.Spawn();
        CustomItemHandler.MarkPendingCustomSpawn(pickup.Serial);
        CustomItemHandler.SpawnedItems[pickup.Serial] = this;

        // NEW: Tell the specific custom item that it just spawned
        OnSpawned(pickup);
        Timing.CallDelayed(0.1f, () =>
        {
            Pickup livePickup = Pickup.Get(pickup.Serial);
            if (livePickup != null && livePickup.Type == VisualType)
            {
                CustomItemHandler.MarkPendingCustomSpawn(pickup.Serial);
                CustomItemHandler.SpawnedItems[pickup.Serial] = this;
            }
        });

        return pickup;
    }

    // NEW: Add this virtual method anywhere in CustomItem.cs
    /// <summary>
    /// Called when the item is spawned naturally into the map.
    /// </summary>
    /// <param name="pickup">The physical pickup that spawned</param>
    protected internal virtual void OnSpawned(Pickup pickup)
    {
    }
    
    /// <summary>
    /// Give the item to the desired player.
    /// </summary>
    /// <param name="player">Player to give the item to</param>
    /// <returns>The given item, or null</returns>
    public Item GrantItem(Player player)
    {
        var item = player.AddItem(VisualType);
        if (item != null)
        {
            CustomItemHandler.MarkPendingCustomSpawn(item.Serial);
            CustomItemHandler.SpawnedItems[item.Serial] = this;
            OnGranted(player, item);
            Timing.CallDelayed(0.1f, () =>
            {
                if (player != null && player.Items.Any(held => held.Serial == item.Serial && held.Type == VisualType))
                    CustomItemHandler.SpawnedItems[item.Serial] = this;
            });
        }

        return item;
    }

    protected internal virtual void OnGranted(Player player, Item item)
    {
    }

    /// <summary>
    /// Subscribe to custom events for this item.
    /// </summary>
    protected internal virtual void SubscribeEvents()
    {
    }

    /// <summary>
    /// Unsubscribe to custom events for this item.
    /// </summary>
    protected internal virtual void UnsubscribeEvents()
    {
    }

    /// <summary>
    /// Called when a player uses an item of this custom item type.
    /// </summary>
    /// <param name="player">The player that used the item</param>
    /// <param name="item">The item that was used</param>
    protected internal virtual void OnUsedItem(Player player, UsableItem item)
    {
    }

    /// <summary>
    /// Called when a player starts using an item of this custom item type.
    /// Return false to prevent the actual item from being used.
    /// </summary>
    /// <param name="player">The player that is using the item</param>
    /// <param name="item">The item that is being used</param>
    /// <returns>Whether the usage is permitted</returns>
    protected internal virtual bool OnUsingItem(Player player, UsableItem item) => true;

    /// <summary>
    /// Called when the player cancels their usage of the item.
    /// </summary>
    /// <param name="player">The player that cancelled the use</param>
    /// <param name="item">The item the usage of has been cancelled</param>
    protected internal virtual void OnCancelUse(Player player, UsableItem item)
    {
    }

    /// <summary>
    /// Called when the player picks up an instance of this item.
    /// </summary>
    /// <param name="player">The player that picked up the item</param>
    /// <param name="item">The item that was picked up</param>
    protected internal virtual void OnPickup(Player player, Item item)
    {
    }

    /// <summary>
    /// Check whether the given item is of this type.
    /// </summary>
    /// <param name="item">The item to check</param>
    /// <returns>Whether it is of this custom type</returns>
    public bool Check(Item item) => Check(item.Serial);

    /// <summary>
    /// Check whether the given serial belongs to an item of this type.
    /// </summary>
    /// <param name="serial">The serial of the item to check</param>
    /// <returns>Whether it is of this custom type</returns>
    protected bool Check(ushort serial)
    {
        var customItem = CustomItemHandler.GetCustomForItem(serial);
        return customItem != null && customItem.Id == Id;
    }

    internal IEnumerable<ushort> SpawnItems()
    {
        return SpawnLocation.GetLocations().Select(x => SpawnItem(x).Serial);
    }

    internal void EquipHint(Player player)
    {
        PlayerDisplay playerDisplay = PlayerDisplay.Get(player);
        playerDisplay.ShowHint(new DynamicHint{
            Text = $"<b>{Name}</b>\n<i>{Description}</i>",
        }, 2f);
    }

    internal void PickupHint(Player player)
    {
        PlayerDisplay playerDisplay = PlayerDisplay.Get(player);
        playerDisplay.ShowHint(new DynamicHint{
            Text = $"You picked up a <b>{Name}</b>",
        }, 2f);
    }
}
