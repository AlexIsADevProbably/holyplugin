using System;
using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using Hazards;
using Interactables.Interobjects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp173Events;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using PlayerRoles;
using PlayerStatsSystem;
using UnityEngine;

namespace Mayhem.Gameplay;

internal static class ScpMayhemService
{
    private const float TantrumTriggerRadius = 4.5f;
    private const float TantrumShootRadius = 2.5f;
    private const float TantrumExplosionProtectionSeconds = 1.25f;
    private const float Scp173Health = 8400f;
    private static readonly HashSet<int> BreakneckPlayers = new();
    private static readonly List<(Vector3 Position, float Until)> TantrumExplosionProtections = new();
    private static bool _scpSlotTaken;

    internal static void Register()
    {
        ServerEvents.WaitingForPlayers += ResetRoundState;
        ServerEvents.RoundStarted += OnRoundStarted;
        PlayerEvents.ChangingRole += OnChangingRole;
        PlayerEvents.ChangedRole += OnChangedRole;
        PlayerEvents.Left += OnPlayerLeft;
        PlayerEvents.Dying += OnPlayerDying;
        PlayerEvents.Hurting += OnPlayerHurting;
        PlayerEvents.InteractingDoor += OnInteractingDoor;
        PlayerEvents.EnteredHazard += OnEnteredHazard;
        PlayerEvents.PlacedBulletHole += OnPlacedBulletHole;
        Scp173Events.BreakneckSpeedChanged += OnBreakneckSpeedChanged;
        Scp173Events.CreatedTantrum += OnCreatedTantrum;
    }

    internal static void Unregister()
    {
        ServerEvents.WaitingForPlayers -= ResetRoundState;
        ServerEvents.RoundStarted -= OnRoundStarted;
        PlayerEvents.ChangingRole -= OnChangingRole;
        PlayerEvents.ChangedRole -= OnChangedRole;
        PlayerEvents.Left -= OnPlayerLeft;
        PlayerEvents.Dying -= OnPlayerDying;
        PlayerEvents.Hurting -= OnPlayerHurting;
        PlayerEvents.InteractingDoor -= OnInteractingDoor;
        PlayerEvents.EnteredHazard -= OnEnteredHazard;
        PlayerEvents.PlacedBulletHole -= OnPlacedBulletHole;
        Scp173Events.BreakneckSpeedChanged -= OnBreakneckSpeedChanged;
        Scp173Events.CreatedTantrum -= OnCreatedTantrum;
        ResetRoundState();
    }

    private static void ResetRoundState()
    {
        _scpSlotTaken = false;
        BreakneckPlayers.Clear();
        TantrumExplosionProtections.Clear();
    }

    private static void OnRoundStarted()
    {
        ResetRoundState();
    }

    private static void OnChangingRole(PlayerChangingRoleEventArgs ev)
    {
        if (!IsRoundScp(ev.NewRole))
            return;

        if (ev.ChangeReason != RoleChangeReason.RoundStart)
            return;

        if (ShouldForce173())
        {
            if (_scpSlotTaken)
            {
                ev.NewRole = RoleTypeId.ClassD;
                ev.SpawnFlags = RoleSpawnFlags.UseSpawnpoint;
                return;
            }

            ev.NewRole = RoleTypeId.Scp173;
            _scpSlotTaken = true;
            return;
        }

        if (Plugin.Instance.Config.DisabledScps.Contains(ev.NewRole) ||
            (Plugin.Instance.Config.LimitScpSpawnsToOne && _scpSlotTaken))
        {
            ev.NewRole = RoleTypeId.ClassD;
            ev.SpawnFlags = RoleSpawnFlags.UseSpawnpoint;
            return;
        }

        _scpSlotTaken = true;
    }

    private static void OnChangedRole(PlayerChangedRoleEventArgs ev)
    {
        if (ev.OldRole == RoleTypeId.Scp173 && ev.NewRole.RoleTypeId != RoleTypeId.Scp173)
            BreakneckPlayers.Remove(ev.Player.PlayerId);

        if (ev.NewRole.RoleTypeId == RoleTypeId.Scp173)
            Timing.CallDelayed(0.35f, () => Set173Health(ev.Player));
    }

    private static void OnPlayerLeft(PlayerLeftEventArgs ev)
    {
        BreakneckPlayers.Remove(ev.Player.PlayerId);
    }

    private static void OnPlayerDying(PlayerDyingEventArgs ev)
    {
        BreakneckPlayers.Remove(ev.Player.PlayerId);
    }

    private static void OnBreakneckSpeedChanged(Scp173BreakneckSpeedChangedEventArgs ev)
    {
        if (ev.Active)
            BreakneckPlayers.Add(ev.Player.PlayerId);
        else
            BreakneckPlayers.Remove(ev.Player.PlayerId);
    }

    private static void OnInteractingDoor(PlayerInteractingDoorEventArgs ev)
    {
        if (ev.Player.Role != RoleTypeId.Scp173 || !BreakneckPlayers.Contains(ev.Player.PlayerId))
            return;

        if (ev.Door is LabApi.Features.Wrappers.BreakableDoor breakableDoor)
        {
            breakableDoor.IsBroken = true;
            ev.IsAllowed = false;
        }
    }

    private static void OnCreatedTantrum(Scp173CreatedTantrumEventArgs ev)
    {
        ev.Tantrum.MaxDistance = TantrumTriggerRadius;
        ev.Tantrum.MaxHeightDistance = 2.5f;
    }

    private static void OnEnteredHazard(PlayerEnteredHazardEventArgs ev)
    {
        if (ev.Hazard.Base is not TantrumEnvironmentalHazard)
            return;

        if (ev.Player.Role == RoleTypeId.Scp173)
        {
            ev.Hazard.Destroy();
            return;
        }

        if (ev.Player.Role.GetTeam() == Team.SCPs)
            return;

        Vector3 position = ev.Hazard.SourcePosition + Vector3.up;
        TantrumExplosionProtections.Add((position, Time.time + TantrumExplosionProtectionSeconds));
        ExplosiveGrenadeProjectile.SpawnActive(position, ItemType.GrenadeHE, ev.Player, 0f);

        foreach (Player target in Player.List.Where(player => player.IsAlive && player.Role.GetTeam() != Team.SCPs && Vector3.Distance(player.Position, position) <= TantrumTriggerRadius))
        {
            ApplyEffect(target, "Burned", 1, 8f);
            ApplyEffect(target, "Concussed", 1, 8f);
            ApplyEffect(target, "Deafened", 1, 8f);
            ApplyEffect(target, "Disabled", 1, 8f);
        }

        ev.Player.ReferenceHub.playerStats.DealDamage(new CustomReasonDamageHandler("SCP-173 Tantrum Trap", 10000f));
        ev.Hazard.Destroy();
    }

    private static void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Player.Role != RoleTypeId.Scp173 || ev.DamageHandler is not ExplosionDamageHandler)
            return;

        TantrumExplosionProtections.RemoveAll(entry => Time.time > entry.Until);
        if (TantrumExplosionProtections.Any(entry => Vector3.Distance(ev.Player.Position, entry.Position) <= TantrumTriggerRadius + 2f))
            ev.IsAllowed = false;
    }

    private static void OnPlacedBulletHole(PlayerPlacedBulletHoleEventArgs ev)
    {
        TantrumHazard tantrum = TantrumHazard.List
            .Where(hazard => !hazard.IsDestroyed)
            .OrderBy(hazard => Vector3.Distance(hazard.SourcePosition, ev.HitPosition))
            .FirstOrDefault(hazard => Vector3.Distance(hazard.SourcePosition, ev.HitPosition) <= TantrumShootRadius);

        tantrum?.Destroy();
    }

    private static void Set173Health(Player player)
    {
        if (player == null || !player.IsAlive || player.Role != RoleTypeId.Scp173)
            return;

        player.MaxHealth = Scp173Health;
        player.Health = Scp173Health;
    }

    private static bool IsRoundScp(RoleTypeId role)
    {
        return role.GetTeam() == Team.SCPs && role != RoleTypeId.Scp0492;
    }

    private static bool ShouldForce173()
    {
        return Plugin.Instance.Config.ForceScp173Spawn &&
               Plugin.Instance.Config.LimitScpSpawnsToOne &&
               !Plugin.Instance.Config.DisabledScps.Contains(RoleTypeId.Scp173);
    }

    private static void ApplyEffect(Player player, string effectName, byte intensity, float duration)
    {
        StatusEffectBase effect = player.ReferenceHub.playerEffectsController.AllEffects
            .FirstOrDefault(activeEffect => string.Equals(activeEffect.GetType().Name, effectName, StringComparison.OrdinalIgnoreCase));

        effect?.ServerSetState(intensity, duration, true);
    }
}
