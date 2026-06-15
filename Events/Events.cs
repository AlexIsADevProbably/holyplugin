using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp049Events;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.CustomHandlers;
using LabApi.Features.Wrappers;
using Mayhem.CustomItems.Legendary;
using Mayhem.CustomItems.Red;
using Mayhem.Snake;
using MEC;
using PlayerRoles;

namespace Mayhem;

public class Events : CustomEventsHandler
{
    public override void OnServerRoundStarted()
    {
        Server.AmmoLimits[ItemType.Ammo9x19] = ushort.MaxValue;
        Server.AmmoLimits[ItemType.Ammo12gauge] = ushort.MaxValue;
        Server.AmmoLimits[ItemType.Ammo44cal] = ushort.MaxValue;
        Server.AmmoLimits[ItemType.Ammo556x45] = ushort.MaxValue;
        Server.AmmoLimits[ItemType.Ammo762x39] = ushort.MaxValue;
        ChaosSnakeService.ClearAll();
    }

    public override void OnPlayerSpawned(PlayerSpawnedEventArgs ev)
    {
        Timing.CallDelayed(0.2f, () =>
        {
            if (ev.Player == null || !ev.Player.IsAlive || ev.Player.Role == RoleTypeId.Tutorial || ev.Player.Role.GetTeam() == Team.SCPs) return;
            ev.Player.AddAmmo(ItemType.Ammo9x19, (ushort)250);
            ev.Player.AddAmmo(ItemType.Ammo12gauge, (ushort)250);
            ev.Player.AddAmmo(ItemType.Ammo44cal, (ushort)250);
            ev.Player.AddAmmo(ItemType.Ammo556x45, (ushort)250);
            ev.Player.AddAmmo(ItemType.Ammo762x39, (ushort)250);
        });
    }

    public override void OnPlayerDying(PlayerDyingEventArgs ev)
    {
        if (ev.Attacker?.Role == RoleTypeId.Scp049)
            ChaosSnakeService.MarkScp049Candidate(ev.Player);
    }

    public override void OnScp049StartingResurrection(Scp049StartingResurrectionEventArgs ev)
    {
        if (ev.CanResurrect && ev.Target != null)
            ChaosSnakeService.MarkScp049Candidate(ev.Target);
    }

    public override void OnScp049ResurrectingBody(Scp049ResurrectingBodyEventArgs ev)
    {
        if (ev.Target != null)
            ChaosSnakeService.MarkScp049Candidate(ev.Target);
    }

    public override void OnPlayerChangedRole(PlayerChangedRoleEventArgs ev)
    {
        ChaosSnakeService.HandleRoleChanged(ev.Player, ev.NewRole.RoleTypeId);
    }

    public override void OnServerWaveRespawning(WaveRespawningEventArgs ev)
    {
        ChaosSnakeService.HandleWaveRespawning(ev);
    }

    public override void OnPlayerLeft(PlayerLeftEventArgs ev)
    {
        ChaosSnakeService.Stop(ev.Player, makeSpectator: false);
        ChaosSnakeService.ClearScp049Candidate(ev.Player);
    }

    public override void OnPlayerProcessingJailbirdMessage(PlayerProcessingJailbirdMessageEventArgs ev)
    {
        Hyperion.HandleJailbirdMessage(ev.Player, ev.Message);
        HellsReckoning.HandleJailbirdMessage(ev.Player, ev.Message);
    }

    public override void OnPlayerProcessedJailbirdMessage(PlayerProcessedJailbirdMessageEventArgs ev)
    {
        Hyperion.HandleJailbirdMessage(ev.Player, ev.Message);
        HellsReckoning.HandleJailbirdMessage(ev.Player, ev.Message);
    }
}
