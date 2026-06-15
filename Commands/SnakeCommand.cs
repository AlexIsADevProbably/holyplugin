using System;
using CommandSystem;
using LabApi.Features.Wrappers;
using Mayhem.Snake;
using PlayerRoles;

namespace Mayhem.Commands;

[CommandHandler(typeof(ClientCommandHandler))]
public sealed class SnakeCommand : ICommand, IUsageProvider
{
    public string Command => "snake";

    public string[] Aliases => Array.Empty<string>();

    public string Description => "Starts spectator snake.";

    public string[] Usage => new[] { "stop|restart" };

    public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
    {
        if (!Player.TryGet(sender, out Player? player))
        {
            response = "Only players can use this command.";
            return false;
        }

        if (player.Role != RoleTypeId.Spectator)
        {
            ChaosSnakeService.Stop(player);
            response = "You can only use .snake while spectating.";
            return false;
        }

        if (ChaosSnakeService.IsScp049Blocked(player))
        {
            response = "You can't use .snake while SCP-049 can resurrect you.";
            return false;
        }

        if (arguments.Count == 0)
        {
            ChaosSnakeService.Start(player);
            response = "Snake started. You were moved to Tutorial and given the real Chaos card.";
            return true;
        }

        string action = arguments.At(0).ToLowerInvariant();
        switch (action)
        {
            case "stop":
            case "quit":
            case "end":
                ChaosSnakeService.Stop(player);
                response = "Snake stopped.";
                return true;
            case "restart":
            case "reset":
                ChaosSnakeService.Start(player, forceReset: true);
                response = "Snake restarted.";
                return true;
            default:
                response = "Usage: .snake stop|restart";
                return false;
        }
    }
}
