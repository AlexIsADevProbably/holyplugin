using System.Collections.Generic;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mayhem.CustomItems;
using MEC;
using UnityEngine;
using Utils;

namespace Mayhem.CustomItems.RollingThunder;

public abstract class E11 : CustomItem
{
    internal static readonly Dictionary<ushort, LightSourceToy> ActiveLights = new();

    private static readonly Color GlowColor = new Color32(0x31, 0x33, 0x00, 0xFF);

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.DroppedItem += AddGlow;
        PlayerEvents.PickedUpItem += RemoveGlow;
        PlayerEvents.Hurt += TargetExplosionProbably;
        PlayerEvents.PlacedBulletHole += BulletHole;
        PlayerEvents.Dying += OnPlayerDied;
        
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.DroppedItem -= AddGlow;
        PlayerEvents.PickedUpItem -= RemoveGlow;
        PlayerEvents.Hurt -= TargetExplosionProbably;
        PlayerEvents.PlacedBulletHole -= BulletHole;
        PlayerEvents.Dying -= OnPlayerDied;
        
        base.UnsubscribeEvents();
    }
    
    private void TargetExplosionProbably(PlayerHurtEventArgs ev)
    {
        if (ev.Attacker == null || !Check(ev.Player.CurrentItem?.Serial ?? 0)) return;
        
        ExplosiveGrenadeProjectile.SpawnActive(ev.Attacker.Camera.transform.position, ItemType.GrenadeHE, ev.Attacker, 0f);
    }

    private void BulletHole(PlayerPlacedBulletHoleEventArgs ev)
    {
        if (!Check(ev.Player.CurrentItem?.Serial ?? 0)) return;

        ExplosiveGrenadeProjectile.SpawnActive(ev.HitPosition, ItemType.GrenadeHE, ev.Player, 0f);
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
