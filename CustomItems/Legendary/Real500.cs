using System.Linq;
using LabApi.Features.Wrappers;
using Mayhem.Utilities;
using Mayhem.Spawnpoints;
using MEC;
using PlayerRoles;
using UnityEngine;

namespace Mayhem.CustomItems.Legendary;

public sealed class Real500 : LegendaryItemBase
{
    public override string Id => "Real500";
    public override string Name => "Real 500";
    public override string Description => "Respawns every dead player as your current role on top of you.";
    public override ItemType VisualType => ItemType.SCP500;
    public override SpawnLocation SpawnLocation => LegendarySpawns.Gr18;

    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        if (!Check(item.Serial))
            return;

        RoleTypeId reviveRole = player.Role;
        Vector3 revivePosition = player.Position;

        foreach (Player deadPlayer in Player.List.Where(target => PlayerUtility.IsRealPlayer(target) && !target.IsAlive && target != player).ToList())
        {
            deadPlayer.SetRole(reviveRole, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.UseSpawnpoint);

            Timing.CallDelayed(0.25f, () =>
            {
                if (deadPlayer.IsAlive)
                    deadPlayer.Position = revivePosition;
            });
        }
    }
}
