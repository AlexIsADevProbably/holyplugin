using LabApi.Features.Wrappers;
using MapGeneration;
using Mayhem.Spawnpoints;
using Mayhem.Spawnpoints.LootSpawn;

namespace Mayhem.CustomItems.Effectorizer;

public class EffectorizerHandler : Effectorizer
{
    public override string Id { get; } = "Effectorizer";
    public override ItemRarity Rarity { get; } = ItemRarity.Rare;
    public override string Name { get; } = "Effectorizer";
    public override string Description { get; } = "A modified FSP-9 that applies a random status effect to the enemy that is shot.";
    
    public override ItemType VisualType { get; } = ItemType.GunFSP9;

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
}