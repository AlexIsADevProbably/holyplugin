using LabApi.Features.Wrappers;

namespace Mayhem.Utilities;

public static class PlayerUtility
{
    public static bool IsRealPlayer(Player player)
    {
        return player != null && !player.IsServer && !player.IsHost && !player.IsNpc && !player.IsDummy;
    }
}
