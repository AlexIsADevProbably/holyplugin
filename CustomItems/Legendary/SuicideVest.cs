using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mayhem.Spawnpoints;
using Mayhem.Spawnpoints.LootSpawn;

namespace Mayhem.CustomItems.Legendary;

public sealed class SuicideVest : LegendaryItemBase
{
    public override string Id => "SuicideVest";
    public override string Name => "Suicide Vest";
    public override string Description => "Explodes on death and deals lethal damage nearby.";
    public override ItemType VisualType => ItemType.ArmorHeavy;

    public override SpawnLocation SpawnLocation => LegendarySpawns.Gr18;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.Dying += OnPlayerDying;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.Dying -= OnPlayerDying;
        base.UnsubscribeEvents();
    }

    private void OnPlayerDying(PlayerDyingEventArgs ev)
    {
        if (!HasItem(ev.Player))
            return;

        SpawnExplosion(ev.Player.Position, ev.Player);
        DamageNearby(ev.Player, ev.Player.Position, 7.5f, 1000f, true, "Suicide Vest");
    }
}

internal static class LegendarySpawns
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
