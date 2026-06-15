using LabApi.Features.Wrappers;
using MapGeneration;
using Mayhem.Spawnpoints;
using Mayhem.Spawnpoints.LootSpawn;

namespace Mayhem.CustomItems.SwitchARoo;

public class SwitchARooHandler : SwitchARoo
{
    public override string Id { get; } = "SwitchARoo";
    public override string Description { get; } = "A coin when flipped, will swap your inventory with someone else's.";
    public override string Name { get; } = "Switch-A-Roo";
    public override ItemType VisualType { get; } = ItemType.Coin;
    public override ItemRarity Rarity { get; } = ItemRarity.Rare;

    public override SpawnLocation SpawnLocation { get; } = new()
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

    protected internal override void OnSpawned(Pickup pickup)
    {
        base.OnSpawned(pickup);
        
        // Attach the glow to the item when it is initially created by the server
        if (pickup.Base.transform != null)
        {
            addextraglow(pickup.Serial, pickup.Base.transform);
        }
    }
}