using LabApi.Features.Wrappers;
using Mayhem.Utilities;
using Mayhem.Spawnpoints;

namespace Mayhem.CustomItems.Legendary;

public sealed class TheAllPill : LegendaryItemBase
{
    public override string Id => "TheAllPill";
    public override string Name => "The All Pill";
    public override string Description => "On consumption, every living player receives one random effect.";
    public override ItemType VisualType => ItemType.SCP500;
    public override SpawnLocation SpawnLocation => LegendarySpawns.Gr18;

    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        if (!Check(item.Serial))
            return;

        foreach (Player target in Player.List)
        {
            if (PlayerUtility.IsRealPlayer(target) && target.IsAlive)
                ApplyRandomAllowedEffect(target, 1, 20f);
        }
    }
}
