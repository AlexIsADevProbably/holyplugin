using System;
using CommandSystem;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace Mayhem.Commands;

[CommandHandler(typeof(ClientCommandHandler))]
public sealed class RoomCommand : ICommand
{
    public string Command => "room";

    public string[] Aliases => new[] { "whereami", "roomname" };

    public string Description => "Shows the room you are currently in.";

    public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
    {
        if (!Player.TryGet(sender, out Player player))
        {
            response = "Only players can use this command.";
            return false;
        }

        Room room = player.Room ?? player.CachedRoom;
        if (room == null)
        {
            response = $"No room found. Position: {Format(player.Position)}";
            return false;
        }

        response = $"Room: {room.Name}\nZone: {room.Zone}\nRoom position: {Format(room.Position)}\nYour position: {Format(player.Position)}";
        return true;
    }

    private static string Format(Vector3 position)
    {
        return $"{position.x:0.##}, {position.y:0.##}, {position.z:0.##}";
    }
}
