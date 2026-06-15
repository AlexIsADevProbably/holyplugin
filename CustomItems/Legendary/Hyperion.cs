using System;
using System.Collections.Generic;
using System.Linq;
using InventorySystem.Items.Jailbird;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mayhem.CustomItems;
using Mayhem.Spawnpoints;
using MEC;
using PlayerStatsSystem;
using UnityEngine;
using JailbirdItem = InventorySystem.Items.Jailbird.JailbirdItem;
using JailbirdMessageType = InventorySystem.Items.Jailbird.JailbirdMessageType;
using Logger = LabApi.Features.Console.Logger;

namespace Mayhem.CustomItems.Legendary;

public sealed class Hyperion : LegendaryItemBase
{
    private const float ExplosionDamage = 225f;
    private const float ExplosionRadius = 6f;
    private const float ExplosionProtectionSeconds = 2f;
    private const float AhpAmount = 60f;
    private const float MaxAhp = 75f;
    private const float AhpDecayPerSecond = 1.5f;
    private const float AhpSustainSeconds = 3f;
    private const float AhpDecayTickSeconds = 1f;
    private const float FallbackChargeExplosionDelay = 1.6f;

    private static readonly Dictionary<int, CoroutineHandle> ActiveChargeCoroutines = new();
    private static readonly HashSet<int> HyperionOwners = new();
    private static readonly Dictionary<int, float> ExplosionProtectionUntil = new();
    private static readonly Dictionary<int, CoroutineHandle> AhpDecayCoroutines = new();

    public override string Id => "Hyperion";
    public override string Name => "Hyperion";
    public override string Description => "An infinite Jailbird that explodes after charging, breaks doors, detonates explosives, and gives decaying AHP.";
    public override ItemType VisualType => ItemType.Jailbird;
    public override SpawnLocation SpawnLocation => LegendarySpawns.Gr18;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.Hurting += OnPlayerHurting;
        PlayerEvents.InteractingDoor += OnInteractingDoor;
        PlayerEvents.DroppingItem += OnDroppingItem;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.Hurting -= OnPlayerHurting;
        PlayerEvents.InteractingDoor -= OnInteractingDoor;
        PlayerEvents.DroppingItem -= OnDroppingItem;
        base.UnsubscribeEvents();
    }

    protected internal override void OnGranted(Player player, Item item)
    {
        MarkOwner(player);
        base.OnGranted(player, item);
    }

    protected internal override void OnPickup(Player player, Item item)
    {
        MarkOwner(player);
        base.OnPickup(player, item);
    }

    public static void HandleJailbirdMessage(Player player, JailbirdMessageType message)
    {
        if (player == null || !player.IsAlive)
            return;

        if (!HasHyperion(player))
            return;

        if (message == JailbirdMessageType.ChargeStarted)
        {
            ArmDelayedExplosion(player);
            return;
        }

        if (message == JailbirdMessageType.Holstered || message == JailbirdMessageType.Broken)
        {
            CancelDelayedExplosion(player.PlayerId);
            return;
        }
    }

    private static void ArmDelayedExplosion(Player player)
    {
        CancelDelayedExplosion(player.PlayerId);

        ushort serial = player.CurrentItem?.Serial ?? 0;
        float delay = GetChargeExplosionDelay(player);
        ActiveChargeCoroutines[player.PlayerId] = Timing.RunCoroutine(DelayedExplosion(player.PlayerId, serial, delay));
    }

    private static void CancelDelayedExplosion(int playerId)
    {
        if (!ActiveChargeCoroutines.TryGetValue(playerId, out CoroutineHandle handle))
            return;

        Timing.KillCoroutines(handle);
        ActiveChargeCoroutines.Remove(playerId);
    }

    private static IEnumerator<float> DelayedExplosion(int playerId, ushort serial, float delay)
    {
        yield return Timing.WaitForSeconds(delay);
        ActiveChargeCoroutines.Remove(playerId);

        Player player = Player.List.FirstOrDefault(target => target.PlayerId == playerId);
        if (player == null || !player.IsAlive || !HasHyperion(player))
            yield break;

        if (serial != 0 && player.CurrentItem?.Serial != serial && player.Items.All(item => item.Serial != serial))
            yield break;

        ExplodeNow(player);
    }

    private static float GetChargeExplosionDelay(Player player)
    {
        if (player.CurrentItem?.Base is JailbirdItem jailbird && jailbird._chargeDuration > 0f)
            return Mathf.Clamp(jailbird._chargeDuration + 0.05f, 0.5f, 10f);

        return FallbackChargeExplosionDelay;
    }

    private static void ExplodeNow(Player player)
    {
        try
        {
            if (player == null || !player.IsAlive)
            {
                return;
            }

            Vector3 position = player.Position + Vector3.up;

            ExplosionProtectionUntil[player.PlayerId] = Time.time + ExplosionProtectionSeconds;
            ExplosiveGrenadeProjectile.SpawnActive(position, ItemType.GrenadeHE, player, 0f);
            GrantDecayingAhp(player);

            if (player.CurrentItem.Base is JailbirdItem jailbird)
            {
                jailbird.TotalChargesPerformed = 0;
            }

        }
        catch (Exception ex)
        {
            Logger.Error($"[Hyperion] Explosion failed: {ex}");
        }
    }

    private static void GrantDecayingAhp(Player player)
    {
        player.ArtificialHealth = Mathf.Min(MaxAhp, player.ArtificialHealth + AhpAmount);

        if (AhpDecayCoroutines.TryGetValue(player.PlayerId, out CoroutineHandle existingDecay))
            Timing.KillCoroutines(existingDecay);

        AhpDecayCoroutines[player.PlayerId] = Timing.RunCoroutine(DecayHyperionAhp(player.PlayerId));
    }

    private static IEnumerator<float> DecayHyperionAhp(int playerId)
    {
        yield return Timing.WaitForSeconds(AhpSustainSeconds);

        while (true)
        {
            Player player = Player.List.FirstOrDefault(target => target.PlayerId == playerId);
            if (player == null || !player.IsAlive || player.ArtificialHealth <= 0f)
                break;

            player.ArtificialHealth = Mathf.Max(0f, player.ArtificialHealth - AhpDecayPerSecond);
            yield return Timing.WaitForSeconds(AhpDecayTickSeconds);
        }

        AhpDecayCoroutines.Remove(playerId);
    }

    private static bool HasHyperion(Player player)
    {
        if (HyperionOwners.Contains(player.PlayerId))
            return true;

        if (player.CurrentItem != null && IsHyperionSerial(player.CurrentItem.Serial))
        {
            MarkOwner(player);
            return true;
        }

        foreach (Item item in player.Items.Where(item => item.Type == ItemType.Jailbird))
        {
            if (!IsHyperionSerial(item.Serial))
                continue;

            MarkOwner(player);
            return true;
        }

        return false;
    }

    private static bool IsHyperionSerial(ushort serial)
    {
        return CustomItemHandler.GetCustomForItem(serial)?.Id == "Hyperion";
    }

    private static void MarkOwner(Player player)
    {
        HyperionOwners.Add(player.PlayerId);
    }

    private void OnDroppingItem(PlayerDroppingItemEventArgs ev)
    {
        if (Check(ev.Item.Serial))
            HyperionOwners.Remove(ev.Player.PlayerId);
    }

    private void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.DamageHandler is not ExplosionDamageHandler)
            return;

        bool protectedVictim = ExplosionProtectionUntil.TryGetValue(ev.Player.PlayerId, out float victimProtectedUntil) && Time.time <= victimProtectedUntil;
        if (protectedVictim)
        {
            ev.IsAllowed = false;
            return;
        }

        if (ev.Attacker == null)
            return;

        bool protectedHyperionBlast = ExplosionProtectionUntil.TryGetValue(ev.Attacker.PlayerId, out float protectedUntil) && Time.time <= protectedUntil;
        bool protectedTarget = ev.Attacker == ev.Player || SameTeam(ev.Attacker, ev.Player);

        if (protectedHyperionBlast && protectedTarget)
            ev.IsAllowed = false;
    }

    private void OnInteractingDoor(PlayerInteractingDoorEventArgs ev)
    {
        if (ev.Player.CurrentItem == null || !Check(ev.Player.CurrentItem.Serial))
            return;

        if (ev.Door is BreakableDoor breakableDoor)
            breakableDoor.IsBroken = true;
    }
}
