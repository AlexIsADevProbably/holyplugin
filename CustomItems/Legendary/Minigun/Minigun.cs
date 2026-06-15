using System.Collections.Generic;
using System.Linq;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mayhem.CustomItems;
using Mayhem.CustomItems.Rare;
using MEC;
using UnityEngine;
using Utils;

namespace Mayhem.CustomItems.RollingThunder;

public abstract class Minigun : CustomItem
{
    internal static readonly Dictionary<ushort, LightSourceToy> ActiveLights = new();
    private readonly HashSet<ushort> _regenerating = new();

    private static readonly Color GlowColor = new Color32(0x31, 0x33, 0x00, 0xFF);

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.DroppedItem += AddGlow;
        PlayerEvents.PickedUpItem += RemoveGlow;
        PlayerEvents.Dying += OnPlayerDied;

        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.DroppedItem -= AddGlow;
        PlayerEvents.PickedUpItem -= RemoveGlow;
        PlayerEvents.Dying -= OnPlayerDied;

        base.UnsubscribeEvents();
    }

    protected internal override void OnGranted(Player player, Item item)
    {
        Autovest.SetFirearmAmmo(item.Serial, 200, additive: false);
        StartRegeneration(item.Serial);
    }

    protected internal override void OnPickup(Player player, Item item)
    {
        StartRegeneration(item.Serial);
    }

    private void StartRegeneration(ushort serial)
    {
        if (!_regenerating.Add(serial))
            return;

        Timing.RunCoroutine(RegenerateAmmo(serial));
    }

    private IEnumerator<float> RegenerateAmmo(ushort serial)
    {
        while (Player.List.Any(player => player.IsAlive && player.Items.Any(item => item.Serial == serial)))
        {
            yield return Timing.WaitForSeconds(0.5f);
            Autovest.SetFirearmAmmo(serial, 200, additive: true);
        }

        _regenerating.Remove(serial);
    }

    private void OnPlayerDied(PlayerDyingEventArgs ev)
    {
        foreach (Item item in ev.Player.Items)
        {
            if (!Check(item.Serial))
                continue;

            Timing.CallDelayed(0.2f, () =>
            {
                Pickup droppedPickup = Pickup.Get(item.Serial);
                if (droppedPickup?.Base.transform != null)
                    addextraglow(droppedPickup.Serial, droppedPickup.Base.transform);
            });
        }
    }

    public void addextraglow(ushort serial, Transform targ)
    {
        if (ActiveLights.TryGetValue(serial, out LightSourceToy light))
            Mayhem.CustomItems.CustomGlow.Configure(light, targ, GlowColor, 0.7f, 0.5f);
        else
            light = Mayhem.CustomItems.CustomGlow.Create(targ, GlowColor, 0.7f, 0.5f);

        ActiveLights[serial] = light;
    }

    private void AddGlow(PlayerDroppedItemEventArgs ev)
    {
        if (!Check(ev.Pickup.Serial))
            return;

        Pickup droppedPickup = ev.Pickup;
        if (droppedPickup?.Base.transform != null)
            addextraglow(droppedPickup.Serial, droppedPickup.Base.transform);
    }

    private void RemoveGlow(PlayerPickedUpItemEventArgs ev)
    {
        if (!Check(ev.Item.Serial) || !ActiveLights.TryGetValue(ev.Item.Serial, out LightSourceToy light))
            return;

        light.Destroy();
        ActiveLights.Remove(ev.Item.Serial);
    }
}
