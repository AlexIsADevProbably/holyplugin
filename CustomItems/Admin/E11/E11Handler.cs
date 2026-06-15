using InventorySystem;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Modules;
using LabApi.Features.Wrappers;
using Mayhem.Spawnpoints;
using Mayhem.Spawnpoints.LootSpawn;
using YamlDotNet.Serialization;
using FirearmPickup = LabApi.Features.Wrappers.FirearmPickup;

namespace Mayhem.CustomItems.RollingThunder;

public class E11Handler : E11
{
    public override string Id { get; } = "E11";
    public override string Description { get; } = "How'd this get here?";
    public override string Name { get; } = "E11";
    public override ItemType VisualType { get; } = ItemType.GunE11SR;
    public override ItemRarity  Rarity { get; } = ItemRarity.None;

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
            firearmPickup.Base.Info.ItemId.TryGetTemplate<Firearm>(out var firearm);
            firearm.ItemSerial = firearmPickup.Serial;
            firearm.TryGetModule<MagazineModule>(out var mag);
            mag.ServerSetInstanceAmmo(firearmPickup.Serial, 40);
        }
    }
    
    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        base.OnUsedItem(player, item);
    }
}