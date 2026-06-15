using System;
using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mayhem.Utilities;
using MEC;
using PlayerRoles;
using PlayerStatsSystem;
using UnityEngine;
using Utils;

namespace Mayhem.CustomItems.Legendary;

public abstract class LegendaryItemBase : CustomItem
{
    protected static readonly Dictionary<ushort, LightSourceToy> ActiveLights = new();
    private static readonly Color GlowColor = new Color32(0xFF, 0xB5, 0x21, 0xFF);

    public override ItemRarity Rarity => ItemRarity.Legendary;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.DroppedItem += AddGlowOnDrop;
        PlayerEvents.PickedUpItem += RemoveGlowOnPickup;
        PlayerEvents.PickedUpArmor += RemoveGlowOnArmorPickup;
        PlayerEvents.Dying += AddGlowOnDeathDrop;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.DroppedItem -= AddGlowOnDrop;
        PlayerEvents.PickedUpItem -= RemoveGlowOnPickup;
        PlayerEvents.PickedUpArmor -= RemoveGlowOnArmorPickup;
        PlayerEvents.Dying -= AddGlowOnDeathDrop;
        base.UnsubscribeEvents();
    }

    protected internal override void OnSpawned(Pickup pickup)
    {
        base.OnSpawned(pickup);

        if (pickup.Base.transform != null)
            AddGlow(pickup.Serial, pickup.Base.transform);
    }

    protected void AddGlow(ushort serial, Transform target)
    {
        if (!ActiveLights.TryGetValue(serial, out LightSourceToy light))
        {
            ActiveLights[serial] = CustomGlow.Create(target, GlowColor, 0.8f, 0.65f);
            return;
        }

        CustomGlow.Configure(light, target, GlowColor, 0.8f, 0.65f);
    }

    protected bool HasItem(Player player)
    {
        return player?.Items != null && player.Items.Any(item => Check(item.Serial));
    }

    protected static bool SameTeam(Player first, Player second)
    {
        return first != null && second != null && first.Role.GetTeam() == second.Role.GetTeam();
    }

    protected static IEnumerable<Player> AlivePlayersNear(Vector3 position, float radius)
    {
        float sqrRadius = radius * radius;
        return Player.List.Where(player => PlayerUtility.IsRealPlayer(player) && player.IsAlive && (player.Position - position).sqrMagnitude <= sqrRadius);
    }

    protected static void SpawnExplosion(Vector3 position, Player owner)
    {
        ExplosiveGrenadeProjectile.SpawnActive(position, ItemType.GrenadeHE, owner, 0f);
    }

    protected static void DamageNearby(Player owner, Vector3 position, float radius, float damage, bool damageTeammates, string reason)
    {
        foreach (Player target in AlivePlayersNear(position, radius))
        {
            if (!damageTeammates && SameTeam(owner, target))
                continue;

            if (target == owner)
                continue;

            target.ReferenceHub.playerStats.DealDamage(new CustomReasonDamageHandler(reason, damage));
        }
    }

    protected static void ApplyRandomAllowedEffect(Player target, byte intensity, float duration)
    {
        StatusEffectBase[] validEffects = target.ReferenceHub.playerEffectsController.AllEffects
            .Where(RandomEffectUtility.IsSafeRandomEffect)
            .ToArray();

        if (validEffects.Length == 0)
            return;

        StatusEffectBase effect = validEffects[UnityEngine.Random.Range(0, validEffects.Length)];
        effect.ServerSetState(intensity, duration, true);
    }

    private void AddGlowOnDrop(PlayerDroppedItemEventArgs ev)
    {
        if (!Check(ev.Pickup.Serial))
            return;

        if (ev.Pickup?.Base.transform != null)
            AddGlow(ev.Pickup.Serial, ev.Pickup.Base.transform);
    }

    private void RemoveGlowOnPickup(PlayerPickedUpItemEventArgs ev)
    {
        if (!Check(ev.Item.Serial) || !ActiveLights.TryGetValue(ev.Item.Serial, out LightSourceToy light))
            return;

        light.Destroy();
        ActiveLights.Remove(ev.Item.Serial);
    }

    private void RemoveGlowOnArmorPickup(PlayerPickedUpArmorEventArgs ev)
    {
        if (!Check(ev.BodyArmorItem.Serial) || !ActiveLights.TryGetValue(ev.BodyArmorItem.Serial, out LightSourceToy light))
            return;

        light.Destroy();
        ActiveLights.Remove(ev.BodyArmorItem.Serial);
    }

    private void AddGlowOnDeathDrop(PlayerDyingEventArgs ev)
    {
        foreach (Item item in ev.Player.Items)
        {
            if (!Check(item.Serial))
                continue;

            Timing.CallDelayed(0.2f, () =>
            {
                Pickup pickup = Pickup.Get(item.Serial);
                if (pickup?.Base.transform != null)
                    AddGlow(pickup.Serial, pickup.Base.transform);
            });
        }
    }
}
