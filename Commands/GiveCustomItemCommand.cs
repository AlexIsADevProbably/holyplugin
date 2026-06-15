using System;
using System.Linq;
using CommandSystem;
using LabApi.Features.Wrappers;
using Mayhem.CustomItems;
using RemoteAdmin;

namespace Mayhem.Commands;

[CommandHandler(typeof(RemoteAdminCommandHandler))]
public sealed class GiveCustomItemCommand : ICommand, IUsageProvider
{
    public string Command => "givecustomitem";
    public string[] Aliases => new[] { "gci", "mayhemitem" };
    public string Description => "Gives a Mayhem custom item to a player.";
    public string[] Usage => new[] { "player", "item" };

    public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
    {
        if (arguments.Count < 2)
        {
            response = $"Usage: {Command} <player> <item>\nItems: {ItemList()}";
            return false;
        }

        if (!TryFindPlayer(arguments.At(0), out Player target))
        {
            response = $"Could not find player '{arguments.At(0)}'.";
            return false;
        }

        string itemQuery = string.Join(" ", arguments.Skip(1));
        if (!CustomItemHandler.TryGetCustomItem(itemQuery, out CustomItem customItem))
        {
            response = $"Could not find item '{itemQuery}'.\nItems: {ItemList()}";
            return false;
        }

        Item item = customItem.GrantItem(target);
        if (item == null)
        {
            response = $"Failed to give {customItem.Name} to {target.Nickname}.";
            return false;
        }

        response = $"Gave {customItem.Name} to {target.Nickname}.";
        return true;
    }

    private static bool TryFindPlayer(string query, out Player player)
    {
        player = Player.List.FirstOrDefault(candidate =>
            string.Equals(candidate.PlayerId.ToString(), query, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(candidate.UserId, query, StringComparison.OrdinalIgnoreCase) ||
            candidate.Nickname.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);

        return player != null;
    }

    private static string ItemList()
    {
        return string.Join(", ", CustomItemHandler.RegisteredItems.Select(item => item.Id));
    }
}
