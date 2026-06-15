using System.Collections.Generic;
using System.Linq;
using System;
using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp914Events;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mayhem.Utilities;
using MEC;
using PlayerRoles;
using PlayerStatsSystem;
using UnityEngine;
using Hint = HintServiceMeow.Core.Models.Hints.Hint;
using Logger = LabApi.Features.Console.Logger;

namespace Mayhem.CustomItems.Effectorizer;

public abstract class Effectorizer : CustomItem
{
    internal static readonly Dictionary<ushort, LightSourceToy> ActiveLights = new();
    private static readonly Color GlowColor = new Color32(0x00, 0x70, 0xDD, 0xFF);
    
    protected internal override void SubscribeEvents()
    {
        PlayerEvents.Hurting += OnPlayerHurting;
        Scp914Events.ProcessingPickup += OnUpgradingPickup;
        Scp914Events.ProcessingInventoryItem += OnUpgradingInventoryItem;
        PlayerEvents.Dying += OnPlayerDied;
        PlayerEvents.DroppedItem += AddGlow;
        PlayerEvents.PickedUpItem += RemoveGlow;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.Hurting -= OnPlayerHurting;
        Scp914Events.ProcessingPickup -= OnUpgradingPickup;
        Scp914Events.ProcessingInventoryItem -= OnUpgradingInventoryItem;
        PlayerEvents.Dying -= OnPlayerDied;
        PlayerEvents.DroppedItem -= AddGlow;
        PlayerEvents.PickedUpItem -= RemoveGlow;
        base.UnsubscribeEvents();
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
                addextraglow(droppedPickup.Serial, droppedPickup.Base.transform);
        }
    }

    private void RemoveGlow(PlayerPickedUpItemEventArgs ev)
    {
        if (!Check(ev.Item.Serial) || !ActiveLights.TryGetValue(ev.Item.Serial, out var light)) return;

        light.Destroy();
        ActiveLights.Remove(ev.Item.Serial);
    }
    
    private void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Attacker == null || ev.Attacker == ev.Player)
            return;

        if (ev.DamageHandler is not FirearmDamageHandler || !IsHeldEffectorizer(ev.Attacker))
            return;

        if (SameTeam(ev.Attacker, ev.Player))
        {
            ev.IsAllowed = false;
            return;
        }

        ApplyRandomEffect(ev.Player, ev.Attacker);
    }

    private bool IsHeldEffectorizer(Player player)
    {
        return player?.CurrentItem != null &&
               player.CurrentItem.Type == VisualType &&
               Check(player.CurrentItem.Serial);
    }

    private static bool SameTeam(Player first, Player second)
    {
        return first != null && second != null && first.Role.GetTeam() == second.Role.GetTeam();
    }

    private void ApplyRandomEffect(Player target, Player attacker)
    {
        var allEffects = target.ReferenceHub.playerEffectsController.AllEffects;

        var validEffects = allEffects.Where(RandomEffectUtility.IsSafeRandomEffect).ToArray();
        
        var randomEffect = validEffects[UnityEngine.Random.Range(0, validEffects.Length)];
        string effectName = randomEffect.GetType().Name;

        byte currentIntensity = randomEffect.Intensity;
        byte newIntensity = (byte)(currentIntensity < 255 ? currentIntensity + 1 : 255);
        randomEffect.ServerSetState(newIntensity, 5f, true);
    }

    private void OnUpgradingPickup(Scp914ProcessingPickupEventArgs ev)
    {
        if (Check(ev.Pickup.Serial))
        {
            ev.IsAllowed = false;
        }
    }

    private void OnUpgradingInventoryItem(Scp914ProcessingInventoryItemEventArgs ev)
    {
        if (Check(ev.Item.Serial))
        {
            ev.IsAllowed = false;
        }
    }
}
