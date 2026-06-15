using System.Linq;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Modules;
using LabApi.Features.Wrappers;
using Mayhem.Spawnpoints;
using Mayhem.Spawnpoints.LootSpawn;
using YamlDotNet.Serialization;
using FirearmPickup = LabApi.Features.Wrappers.FirearmPickup;

namespace Mayhem.CustomItems.RollingThunder;

public class RollingHandler : RollingBase
{
    public override string Id { get; } = "RollingThunder";
    public override string Description { get; } = "A revolver with 4 bullets that explodes where shots land and regenerates ammo.";
    public override string Name { get; } = "Rolling Thunder";
    public override ItemType VisualType { get; } = ItemType.GunRevolver;
    public override ItemRarity  Rarity { get; } = ItemRarity.Legendary;

    public override SpawnLocation SpawnLocation { get; } =  new()
    {
        Points = new ISpawnPoint[]
        {
            new LootSpawnPoint
            {
                Chance = 100,
                Point = LootPoint.Gr18Containment
            },
        }
    };

    protected internal override void OnSpawned(Pickup pickup)
    {
        base.OnSpawned(pickup);
        
        if (pickup.Base.transform != null)
        {
            addextraglow(pickup.Serial, pickup.Base.transform);
        }
        if (pickup is FirearmPickup firearmPickup)
        {
            if (InventoryItemLoader.AvailableItems.TryGetValue(pickup.Type, out ItemBase itemTemplate) && itemTemplate is Firearm firearm)
            {
                if (firearm.Modules.FirstOrDefault(m => m is MagazineModule) is MagazineModule magazineModule)
                {
                    magazineModule.ServerSetInstanceAmmo(pickup.Serial, 4);
                }
            }
        }
    }
    
    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        base.OnUsedItem(player, item);
    }
}
