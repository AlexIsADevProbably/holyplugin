using System.Collections.Generic;
using System.Linq;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mayhem.CustomItems;
using Mayhem.CustomItems.Rare;
using MEC;
using PlayerRoles;
using PlayerStatsSystem;
using UnityEngine;
using Utils;

namespace Mayhem.CustomItems.RollingThunder;

public abstract  class RollingBase : CustomItem
{
    internal static readonly Dictionary<ushort, LightSourceToy> ActiveLights = new();
    private readonly Dictionary<ushort, float> _lastExplosionTime = new();

    private static readonly Color GlowColor = new Color32(0x31, 0x33, 0x00, 0xFF);

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.DroppedItem += AddGlow;
        PlayerEvents.PickedUpItem += RemoveGlow;
        PlayerEvents.Hurting += TargetExplosionProbably;
        PlayerEvents.PlacedBulletHole += BulletHole;
        PlayerEvents.Dying += OnPlayerDied;
        
        base.SubscribeEvents();
    }

    protected internal override void OnGranted(Player player, Item item)
    {
        Autovest.SetFirearmAmmo(item.Serial, 4, additive: false);
        Timing.RunCoroutine(RegenerateAmmo(player, item.Serial));
    }

    protected internal override void OnPickup(Player player, Item item)
    {
        Timing.RunCoroutine(RegenerateAmmo(player, item.Serial));
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.DroppedItem -= AddGlow;
        PlayerEvents.PickedUpItem -= RemoveGlow;
        PlayerEvents.Hurting -= TargetExplosionProbably;
        PlayerEvents.PlacedBulletHole -= BulletHole;
        PlayerEvents.Dying -= OnPlayerDied;
        
        base.UnsubscribeEvents();
    }
    
    private void TargetExplosionProbably(PlayerHurtingEventArgs ev)
    {
        if (ev.Attacker?.CurrentItem == null ||
            !Check(ev.Attacker.CurrentItem.Serial) ||
            ev.Attacker.CurrentItem.Type != ItemType.GunRevolver ||
            ev.DamageHandler is not FirearmDamageHandler)
            return;

        if (SameTeam(ev.Attacker, ev.Player))
            return;

        ExplodeOnce(ev.Attacker.CurrentItem.Serial, ev.Player.Position + Vector3.up, ev.Attacker);
    }

    private void BulletHole(PlayerPlacedBulletHoleEventArgs ev)
    {
        if (ev.Player.CurrentItem == null ||
            ev.Player.CurrentItem.Type != ItemType.GunRevolver ||
            !Check(ev.Player.CurrentItem.Serial))
        {
            return;
        }

        ExplodeOnce(ev.Player.CurrentItem.Serial, ev.HitPosition, ev.Player);
    }

    private void ExplodeOnce(ushort serial, Vector3 position, Player owner)
    {
        if (_lastExplosionTime.TryGetValue(serial, out float lastTime) && Time.time - lastTime < 0.08f)
            return;

        _lastExplosionTime[serial] = Time.time;
        ExplosiveGrenadeProjectile.SpawnActive(position, ItemType.GrenadeHE, owner, 0f);
    }

    private static bool SameTeam(Player first, Player second)
    {
        return first != null && second != null && first.Role.GetTeam() == second.Role.GetTeam();
    }

    private IEnumerator<float> RegenerateAmmo(Player player, ushort serial)
    {
        while (player != null && player.IsAlive && player.Items.Any(item => item.Serial == serial))
        {
            yield return Timing.WaitForSeconds(15f);
            Autovest.SetFirearmAmmo(serial, 1, additive: true);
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
