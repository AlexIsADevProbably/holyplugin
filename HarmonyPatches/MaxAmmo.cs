using CameraShaking;
using HarmonyLib;
using InventorySystem.Items.Firearms.Modules;
using LabApi.Features.Console;
using Mayhem.CustomItems;
using UnityEngine;

namespace Mayhem.HarmonyPatches;

public class MaxAmmo
{
    [HarmonyPatch(typeof(MagazineModule), nameof(MagazineModule.AmmoMax), MethodType.Getter)]
    internal static class MaxAmmoPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(MagazineModule __instance, ref int __result)
        {
            var customItem = CustomItemHandler.GetCustomForItem(__instance.ItemSerial);
            var id = customItem?.Id;
            if (id == "E11")
            {
                __result = 5;
                return false;
            }

            if (id == "Minigun")
            {
                __result = 200;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(CylinderAmmoModule), nameof(CylinderAmmoModule.AmmoMax), MethodType.Getter)]
    internal static class RevolverCylinderPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(CylinderAmmoModule __instance, ref int __result)
        {
            var customItem = CustomItemHandler.GetCustomForItem(__instance.ItemSerial);

            if (customItem?.Id == "RollingThunder")
            {
                __result = 4;
                return false;
            }

            return true;
        }
    }
}
