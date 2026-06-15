using System;
using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp914Events;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mayhem.Utilities;
using Mayhem.Spawnpoints;
using Mayhem.Spawnpoints.LootSpawn;
using MEC;
using PlayerRoles;
using PlayerStatsSystem;
using Scp914;
using UnityEngine;

namespace Mayhem.CustomItems.Rare;

public abstract class RareItemBase : CustomItem
{
    private static readonly Color GlowColor = new Color32(0x00, 0x70, 0xDD, 0xFF);
    private readonly Dictionary<ushort, LightSourceToy> _activeLights = new();

    public override ItemRarity Rarity => ItemRarity.Rare;
    public override SpawnLocation SpawnLocation => RareSpawns.Gr18;

    protected virtual bool AllowScp914Upgrade => false;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.DroppedItem += AddGlowOnDrop;
        PlayerEvents.PickedUpItem += RemoveGlowOnPickup;
        PlayerEvents.PickedUpArmor += RemoveGlowOnArmorPickup;
        PlayerEvents.Dying += AddGlowOnDeathDrop;
        Scp914Events.ProcessingPickup += OnProcessingPickup;
        Scp914Events.ProcessingInventoryItem += OnProcessingInventoryItem;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.DroppedItem -= AddGlowOnDrop;
        PlayerEvents.PickedUpItem -= RemoveGlowOnPickup;
        PlayerEvents.PickedUpArmor -= RemoveGlowOnArmorPickup;
        PlayerEvents.Dying -= AddGlowOnDeathDrop;
        Scp914Events.ProcessingPickup -= OnProcessingPickup;
        Scp914Events.ProcessingInventoryItem -= OnProcessingInventoryItem;
        base.UnsubscribeEvents();
    }

    protected internal override void OnSpawned(Pickup pickup)
    {
        base.OnSpawned(pickup);

        if (pickup.Base.transform != null)
            AddGlow(pickup.Serial, pickup.Base.transform);
    }

    protected static bool SameTeam(Player first, Player second)
    {
        return first != null && second != null && first.Role.GetTeam() == second.Role.GetTeam();
    }

    protected static bool IsScp(Player player)
    {
        return player != null && player.Role.GetTeam() == Team.SCPs;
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

            target.ReferenceHub.playerStats.DealDamage(new CustomReasonDamageHandler(reason, damage));
        }
    }

    protected static void ApplyEffectByName(Player player, string effectName, byte intensity, float duration)
    {
        StatusEffectBase effect = player.ReferenceHub.playerEffectsController.AllEffects
            .FirstOrDefault(activeEffect => string.Equals(activeEffect.GetType().Name, effectName, StringComparison.OrdinalIgnoreCase));

        if (effect == null)
            return;

        bool isMovementBoost = string.Equals(effect.GetType().Name, "MovementBoost", StringComparison.OrdinalIgnoreCase);
        if (isMovementBoost)
        {
            if (duration >= 900f)
                intensity = (byte)Mathf.Min(intensity, 100);

            effect.ServerSetState(intensity, duration, false);
            return;
        }

        effect.ServerSetState(intensity, duration, true);
    }

    protected static void ApplyFirstEffectByName(Player player, string[] effectNames, byte intensity, float duration)
    {
        foreach (string effectName in effectNames)
        {
            StatusEffectBase effect = player.ReferenceHub.playerEffectsController.AllEffects
                .FirstOrDefault(activeEffect => string.Equals(activeEffect.GetType().Name, effectName, StringComparison.OrdinalIgnoreCase));

            if (effect == null)
                continue;

            effect.ServerSetState(intensity, duration, true);
            return;
        }
    }

    protected virtual void OnProcessingPickup(Scp914ProcessingPickupEventArgs ev)
    {
        if (Check(ev.Pickup.Serial) && !AllowScp914Upgrade)
            ev.IsAllowed = false;
    }

    protected virtual void OnProcessingInventoryItem(Scp914ProcessingInventoryItemEventArgs ev)
    {
        if (Check(ev.Item.Serial) && !AllowScp914Upgrade)
            ev.IsAllowed = false;
    }

    protected void TryUpgradeInventory(Scp914ProcessingInventoryItemEventArgs ev, float chance, CustomItem targetItem)
    {
        if (!Check(ev.Item.Serial))
            return;

        ev.IsAllowed = false;
        if (ev.KnobSetting != Scp914KnobSetting.VeryFine || UnityEngine.Random.value > chance)
            return;

        ev.Player.RemoveItem(ev.Item);
        targetItem.GrantItem(ev.Player);
    }

    private void AddGlow(ushort serial, Transform target)
    {
        if (!_activeLights.TryGetValue(serial, out LightSourceToy light))
        {
            _activeLights[serial] = CustomGlow.Create(target, GlowColor, 0.7f, 0.5f);
            return;
        }

        CustomGlow.Configure(light, target, GlowColor, 0.7f, 0.5f);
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
        if (!Check(ev.Item.Serial) || !_activeLights.TryGetValue(ev.Item.Serial, out LightSourceToy light))
            return;

        light.Destroy();
        _activeLights.Remove(ev.Item.Serial);
    }

    private void RemoveGlowOnArmorPickup(PlayerPickedUpArmorEventArgs ev)
    {
        if (!Check(ev.BodyArmorItem.Serial) || !_activeLights.TryGetValue(ev.BodyArmorItem.Serial, out LightSourceToy light))
            return;

        light.Destroy();
        _activeLights.Remove(ev.BodyArmorItem.Serial);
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

internal static class RareSpawns
{
    internal static SpawnLocation Gr18 => new()
    {
        Points = new ISpawnPoint[]
        {
            new LootSpawnPoint
            {
                Chance = 100,
                Point = LootPoint.Gr18Containment
            }
        }
    };
}
