using System.Collections.Generic;
using LabApi.Features.Wrappers;
using MapGeneration;

namespace Mayhem.Utilities;

internal static class RoomBlacklist
{
    private static readonly HashSet<RoomName> BlacklistedRooms = new()
    {
        RoomName.EzCollapsedTunnel,
        RoomName.EzEvacShelter,
        RoomName.Hcz096,
        RoomName.HczTestroom
    };

    internal static bool IsBlacklisted(RoomName roomName)
    {
        return BlacklistedRooms.Contains(roomName);
    }

    internal static bool IsAllowed(Room room)
    {
        return room != null && !IsBlacklisted(room.Name);
    }

    internal static bool IsInBlacklistedRoom(Player player)
    {
        Room room = player?.Room ?? player?.CachedRoom;
        return room != null && IsBlacklisted(room.Name);
    }
}
