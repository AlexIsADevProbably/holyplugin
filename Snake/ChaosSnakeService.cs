using System;
using System.Collections.Generic;
using System.Linq;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Keycards;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using PlayerRoles;

namespace Mayhem.Snake;

public static class ChaosSnakeService
{
    private const ItemType SnakeCardType = ItemType.KeycardChaosInsurgency;

    private static readonly Dictionary<Player, Session> Sessions = new();
    private static readonly HashSet<string> Scp049BlockedPlayers = new();

    public static bool IsActive(Player player) => Sessions.ContainsKey(player);

    public static bool IsScp049Blocked(Player player) => !string.IsNullOrEmpty(player.UserId) && Scp049BlockedPlayers.Contains(player.UserId);

    public static void Start(Player player, bool forceReset = false)
    {
        if (forceReset)
            Stop(player);
        else if (Sessions.ContainsKey(player))
            return;

        if (player.Role != RoleTypeId.Spectator)
            return;

        player.SetRole(RoleTypeId.Tutorial, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.UseSpawnpoint);
        Sessions[player] = new Session();

        Timing.CallDelayed(0.25f, () => GiveAndOpenCard(player));
    }

    public static void Stop(Player player, bool makeSpectator = true)
    {
        if (!Sessions.TryGetValue(player, out Session session))
            return;

        RemoveSessionCard(player, session);
        Sessions.Remove(player);

        if (makeSpectator && player.Role == RoleTypeId.Tutorial)
            player.SetRole(RoleTypeId.Spectator, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);
    }

    public static void ClearAll()
    {
        foreach (Player player in Sessions.Keys.ToList())
            Stop(player, makeSpectator: false);

        Sessions.Clear();
        Scp049BlockedPlayers.Clear();
    }

    public static void MarkScp049Candidate(Player player)
    {
        if (!string.IsNullOrEmpty(player.UserId))
            Scp049BlockedPlayers.Add(player.UserId);
    }

    public static void ClearScp049Candidate(Player player)
    {
        if (!string.IsNullOrEmpty(player.UserId))
            Scp049BlockedPlayers.Remove(player.UserId);
    }

    public static void HandleWaveRespawning(WaveRespawningEventArgs ev)
    {
        if (!ev.IsAllowed || Sessions.Count == 0 || ev.Roles.Count == 0)
            return;

        RoleTypeId fallbackRole = ev.Roles.Values.First();

        foreach (Player player in Sessions.Keys.ToList())
        {
            if (player.Role != RoleTypeId.Tutorial)
                continue;

            Stop(player, makeSpectator: false);
            ev.Roles[player] = fallbackRole;
        }
    }

    public static void HandleRoleChanged(Player player, RoleTypeId newRole)
    {
        if (newRole != RoleTypeId.Tutorial)
            Stop(player, makeSpectator: false);

        if (newRole != RoleTypeId.Spectator && newRole != RoleTypeId.Tutorial)
            ClearScp049Candidate(player);
    }

    private static void GiveAndOpenCard(Player player)
    {
        if (!Sessions.TryGetValue(player, out Session session) || player.Role != RoleTypeId.Tutorial)
            return;

        ItemBase item = player.ReferenceHub.inventory.ServerAddItem(SnakeCardType, ItemAddReason.AdminCommand);
        if (item is not ChaosKeycardItem card)
            return;

        session.Card = card;
        player.ReferenceHub.inventory.ServerSelectItem(card.ItemSerial);
        OpenInspect(card);
    }

    private static void RemoveSessionCard(Player player, Session session)
    {
        if (session.Card == null)
            return;

        player.RemoveItem(session.Card);
        session.Card = null;
    }

    private static void OpenInspect(ChaosKeycardItem card)
    {
        byte[] inspectPayload =
        {
            2, // KeycardItem.MsgType.Inspect
            1
        };

        using NetworkReaderPooled reader = NetworkReaderPool.Get(new ArraySegment<byte>(inspectPayload));
        card.ServerProcessCmd(reader);
    }

    private sealed class Session
    {
        public ChaosKeycardItem? Card { get; set; }
    }
}
