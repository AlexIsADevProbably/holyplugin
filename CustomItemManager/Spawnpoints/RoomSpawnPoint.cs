using System.Linq;
using LabApi.Features.Wrappers;
using MapGeneration;
using Mayhem.Utilities;
using UnityEngine;

namespace Mayhem.Spawnpoints;

/// <summary>
/// Indicates a spawn point within a room. These are custom locations within a room.
/// </summary>
public class RoomSpawnPoint : ISpawnPoint
{
    /// <inheritdoc />
    public int Chance { get; set; }

    /// <summary>
    /// The room to spawn in.
    /// </summary>
    public RoomName Name;

    /// <summary>
    /// The offset to spawn in within the room.
    /// </summary>
    public Vector3 Position;

    /// <inheritdoc />
    public bool CanUse()
    {
        return !RoomBlacklist.IsBlacklisted(Name) && Room.List.Any(x => x.Name == Name);
    }

    /// <inheritdoc />
    public Vector3 GetLocation()
    {
        if (RoomBlacklist.IsBlacklisted(Name))
            return Vector3.zero;

        var room = Room.Get(Name).FirstOrDefault();
        return room == null ? Vector3.zero : room.Transform.TransformPoint(Position);
    }
}
