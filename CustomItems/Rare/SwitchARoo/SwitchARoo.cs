using System.Collections.Generic;
using System.Linq;
using HintServiceMeow.Core.Models.Hints;
using HintServiceMeow.Core.Utilities;
using InventorySystem.Items;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mayhem.Utilities;
using MEC;
using UnityEngine;
using Hint = HintServiceMeow.Core.Models.Hints.Hint;

namespace Mayhem.CustomItems.SwitchARoo;

public abstract class SwitchARoo : CustomItem
{
    internal static readonly Dictionary<ushort, LightSourceToy> ActiveLights = new();
    
    private static readonly Color GlowColor = new Color32(0x00, 0x70, 0xDD, 0xFF); 

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.FlippingCoin += OnFlippingCoin;
        PlayerEvents.DroppedItem += AddGlow;
        PlayerEvents.PickedUpItem += RemoveGlow;
        PlayerEvents.Dying += OnPlayerDied;
        
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.FlippingCoin -= OnFlippingCoin;
        PlayerEvents.DroppedItem -= AddGlow;
        PlayerEvents.PickedUpItem -= RemoveGlow;
        PlayerEvents.Dying -= OnPlayerDied;
        
        base.UnsubscribeEvents();
    }

private void OnFlippingCoin(PlayerFlippingCoinEventArgs ev)
    {
        if (!Check(ev.Item.Serial)) return;

        ev.Player.RemoveItem(ev.Item);
        
        var validTargets = Player.List.Where(p => PlayerUtility.IsRealPlayer(p) && p.IsAlive && p != ev.Player).ToList();
        
        if (validTargets.Count == 0)
        {
            PlayerDisplay playerDisplay = PlayerDisplay.Get(ev.Player);
            playerDisplay.ShowHint(new Hint{
                Text = "<b><color=red>Swap Failed: No other alive players found.</color></b>",
            }, 3f);
            return;
        }
        
        var target = validTargets[UnityEngine.Random.Range(0, validTargets.Count)];

        var playerItems = ev.Player.Items.Select(InventorySnapshot.FromItem).ToList();
        var targetItems = target.Items.Select(InventorySnapshot.FromItem).ToList();
        var ammoTypes = new[] 
        { 
            ItemType.Ammo12gauge, 
            ItemType.Ammo556x45, 
            ItemType.Ammo44cal, 
            ItemType.Ammo762x39, 
            ItemType.Ammo9x19 
        };

        var playerAmmo = new Dictionary<ItemType, ushort>();
        var targetAmmo = new Dictionary<ItemType, ushort>();

        foreach (var ammoType in ammoTypes)
        {
            playerAmmo[ammoType] = ev.Player.GetAmmo(ammoType);
            targetAmmo[ammoType] = target.GetAmmo(ammoType);
        }
        
        ev.Player.ClearInventory();
        target.ClearInventory();

        foreach (var itemSnapshot in targetItems)
            itemSnapshot.Grant(ev.Player);

        foreach (var itemSnapshot in playerItems)
            itemSnapshot.Grant(target);
        
        foreach (var ammo in targetAmmo)
        {
            ev.Player.SetAmmo(ammo.Key, ammo.Value);
        }

        foreach (var ammo in playerAmmo)
        {
            target.SetAmmo(ammo.Key, ammo.Value);
        }
        
        PlayerDisplay evPlayerDisplay = PlayerDisplay.Get(ev.Player);
        evPlayerDisplay.ShowHint(new DynamicHint{
            Text = $"<b><color=#0070DD>Switch-A-Roo!</color></b>\nYou swapped inventories with {target.Nickname}!",
        }, 5f);

        PlayerDisplay targetDisplay = PlayerDisplay.Get(target);
        targetDisplay.ShowHint(new DynamicHint{
            Text = $"<b><color=#0070DD>Switch-A-Roo!</color></b>\nYour inventory was magically swapped!",
        }, 5f);
    }

    private readonly struct InventorySnapshot
    {
        private readonly ItemType _type;
        private readonly CustomItem _customItem;

        private InventorySnapshot(ItemType type, CustomItem customItem)
        {
            _type = type;
            _customItem = customItem;
        }

        internal static InventorySnapshot FromItem(Item item)
        {
            return new InventorySnapshot(item.Type, CustomItemHandler.GetCustomForItem(item.Serial));
        }

        internal void Grant(Player player)
        {
            if (_customItem != null)
                _customItem.GrantItem(player);
            else
                player.AddItem(_type);
        }
    }

    private void OnPlayerDied(PlayerDyingEventArgs ev)
    {
        foreach (var item in ev.Player.Items)
        {
            if (Check(item.Serial))
            {
                Timing.CallDelayed(0.2f, () => 
                {
                    var droppedPickup = Pickup.Get(item.Serial); 
                    if (droppedPickup != null && droppedPickup.Base.transform != null)
                    {
                        addextraglow(droppedPickup.Serial, droppedPickup.Base.transform);
                    }
                });
            }
        }
    }
    
    public void addextraglow(ushort serial, Transform targ)
    {
        if (ActiveLights.TryGetValue(serial, out var light))
        {
            Mayhem.CustomItems.CustomGlow.Configure(light, targ, GlowColor, 0.7f, 0.5f);
        }
        else
        {
            light = Mayhem.CustomItems.CustomGlow.Create(targ, GlowColor, 0.7f, 0.5f);
        }

        ActiveLights[serial] = light;
    }
    
    private void AddGlow(PlayerDroppedItemEventArgs ev)
    {
        if (Check(ev.Pickup.Serial))
        {
            var droppedPickup = ev.Pickup; 
            if (droppedPickup?.Base.transform != null)
            {
                addextraglow(droppedPickup.Serial, droppedPickup.Base.transform);
            }
        }
    }

    private void RemoveGlow(PlayerPickedUpItemEventArgs ev)
    {
        if (!Check(ev.Item.Serial) || !ActiveLights.TryGetValue(ev.Item.Serial, out var light)) return;

        light.Destroy();
        ActiveLights.Remove(ev.Item.Serial);
    }
}
