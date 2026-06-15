using LabApi.Features.Wrappers;
using UnityEngine;

namespace Mayhem.CustomItems;

internal static class CustomGlow
{
    internal static LightSourceToy Create(Transform target, Color color, float intensity, float range)
    {
        LightSourceToy light = LightSourceToy.Create(new Vector3(0f, 0.15f, 0f), Quaternion.identity, Vector3.one, target, false);
        Configure(light, target, color, intensity, range);
        light.Spawn();
        return light;
    }

    internal static void Configure(LightSourceToy light, Transform target, Color color, float intensity, float range)
    {
        light.Transform.parent = target;
        light.Transform.localPosition = new Vector3(0f, 0.15f, 0f);
        light.Color = color;
        light.Intensity = intensity;
        light.Range = range;
        light.ShadowType = LightShadows.None;
    }
}
