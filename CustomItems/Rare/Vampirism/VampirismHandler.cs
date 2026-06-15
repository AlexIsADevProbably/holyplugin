using LabApi.Features.Wrappers;
using MapGeneration;
using Mayhem.Spawnpoints;
using Mayhem.Spawnpoints.LootSpawn;

namespace Mayhem.CustomItems.Vampirism;

public class VampirismHandler : Vampirism
{
    public override string Id { get; } = "Vampirism";
    public override string Description { get; } = "An adrenaline that awakens the demon inside you. 👿";
    public override string Name { get; } = "Vampirism";
    public override ItemType VisualType { get; } = ItemType.Adrenaline;
    public override ItemRarity  Rarity { get; } = ItemRarity.Rare;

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
        
        if (pickup.Base.transform != null)
        {
            addextraglow(pickup.Serial, pickup.Base.transform);
        }
    }

    
    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        // Calling base ensures the dictionary state and timers start correctly
        base.OnUsedItem(player, item);
    }
}