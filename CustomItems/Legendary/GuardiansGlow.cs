using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mayhem.Spawnpoints;
using PlayerStatsSystem;
using UnityEngine;

namespace Mayhem.CustomItems.Legendary;

public sealed class GuardiansGlow : LegendaryItemBase
{
    private static readonly HashSet<Player> DeathPrevention = new();

    public override string Id => "GuardiansGlow";
    public override string Name => "Guardian's Glow";
    public override string Description => "Gives you and close teammates Radiance: healing, AHP, and one death save.";
    public override ItemType VisualType => ItemType.Painkillers;
    public override SpawnLocation SpawnLocation => LegendarySpawns.Gr18;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.Dying += OnPlayerDying;
        ServerEvents.RoundStarted += OnRoundStarted;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.Dying -= OnPlayerDying;
        ServerEvents.RoundStarted -= OnRoundStarted;
        base.UnsubscribeEvents();
    }

    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        if (!Check(item.Serial))
            return;

        foreach (Player target in Player.List.Where(target => target.IsAlive && SameTeam(player, target) && (target.Position - player.Position).sqrMagnitude <= 64f))
            ApplyRadiance(target);
    }

    private static void ApplyRadiance(Player player)
    {
        player.EnableEffect<Vitality>(1, 20f);
        player.ArtificialHealth += 75f;
        player.Health = Mathf.Min(player.MaxHealth, player.Health + 50f);
        DeathPrevention.Add(player);
    }

    private void OnPlayerDying(PlayerDyingEventArgs ev)
    {
        if (!DeathPrevention.Remove(ev.Player))
            return;

        ev.IsAllowed = false;
        ev.Player.Health = Mathf.Max(1f, ev.Player.MaxHealth * 0.35f);
        ev.Player.ArtificialHealth += 50f;
        ev.Player.EnableEffect<Invigorated>(1, 8f);
    }

    private static void OnRoundStarted()
    {
        DeathPrevention.Clear();
    }
}
