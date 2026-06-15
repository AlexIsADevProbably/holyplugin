using System.Linq;
using HarmonyLib;
using LabApi.Features.Wrappers;
using Mayhem.Utilities;
using PlayerRoles.PlayableScps.Scp173;

namespace Mayhem.HarmonyPatches;

internal static class Scp173BlinkTimerPatch
{
    [HarmonyPatch(typeof(Scp173BlinkTimer), nameof(Scp173BlinkTimer.TotalCooldownServer), MethodType.Getter)]
    internal static class TotalCooldownServerPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ref float __result)
        {
            int deadPlayers = Player.List.Count(player => PlayerUtility.IsRealPlayer(player) && !player.IsAlive);
            float speedMultiplier = 1f + deadPlayers * 0.05f;
            __result *= 0.5f / speedMultiplier;
        }
    }
}
