using HarmonyLib;
using PlayerRoles;
using PlayerRoles.RoleAssign;

namespace Mayhem.HarmonyPatches;

internal static class ScpSpawnerPatch
{
    private static bool ShouldForce173 =>
        Plugin.Instance?.Config.ForceScp173Spawn == true &&
        Plugin.Instance.Config.LimitScpSpawnsToOne &&
        !Plugin.Instance.Config.DisabledScps.Contains(RoleTypeId.Scp173);

    [HarmonyPatch(typeof(ScpSpawner), nameof(ScpSpawner.MaxSpawnableScps), MethodType.Getter)]
    internal static class MaxSpawnableScpsPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ref int __result)
        {
            if (ShouldForce173)
                __result = 1;
        }
    }

    [HarmonyPatch(typeof(ScpSpawner), nameof(ScpSpawner.NextScp), MethodType.Getter)]
    internal static class NextScpPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ref RoleTypeId __result)
        {
            if (ShouldForce173)
                __result = RoleTypeId.Scp173;
        }
    }

    [HarmonyPatch(typeof(ScpSpawner), nameof(ScpSpawner.RandomLeastFrequentScp), MethodType.Getter)]
    internal static class RandomLeastFrequentScpPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ref RoleTypeId __result)
        {
            if (ShouldForce173)
                __result = RoleTypeId.Scp173;
        }
    }
}
