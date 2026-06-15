using System;
using System.Collections.Generic;
using CustomPlayerEffects;
using System;
using HintServiceMeow.Core.Extension;
using HintServiceMeow.Core.Models.Hints;
using HintServiceMeow.Core.Utilities;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using UnityEngine;
using Hint = HintServiceMeow.Core.Models.Hints.Hint;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp914Events;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using PlayerStatsSystem;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Mayhem.CustomItems.Vampirism;

public abstract class Vampirism : CustomItem
{
    protected readonly Dictionary<Player, CoroutineHandle> ActiveCoroutines = new();
    protected static readonly Dictionary<Player, float> VampirismTime = new();
    protected static readonly Dictionary<Player, int> VampirismKills = new();
    internal static readonly Dictionary<ushort, LightSourceToy> ActiveLights = new();
    private static readonly Color GlowColor = new Color32(0x00, 0x70, 0xDD, 0xFF);
    
    static Vampirism()
    {
        CustomEffectDisplay.Providers.Add(player =>
        {
            if (VampirismTime.TryGetValue(player, out float timeLeft) && timeLeft > 0)
            {
                int kills = VampirismKills.GetValueOrDefault(player, 0);
                int speed = kills * 4;
                int crit = kills * 5;
                
                return $"<color=#8A0303>Vampirism +{speed}% Speed, +{crit}% Crit ({Mathf.CeilToInt(timeLeft)}s)</color>";
            }
            return null;
        });
    }
    
    protected internal override void SubscribeEvents()
    {
        PlayerEvents.Dying += OnPlayerDying;
        PlayerEvents.Hurting += OnPlayerHurting;
        Scp914Events.ProcessingPickup += OnUpgradingPickup;
        Scp914Events.ProcessingInventoryItem += OnUpgradingInventoryItem;
        
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.Dying -= OnPlayerDying;
        PlayerEvents.Hurting -= OnPlayerHurting;
        Scp914Events.ProcessingPickup -= OnUpgradingPickup;
        Scp914Events.ProcessingInventoryItem -= OnUpgradingInventoryItem;
        
        base.UnsubscribeEvents();
    }

    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        if (!Check(item.Serial)) return;

        VampirismTime[player] = 35f;
        VampirismKills[player] = 0;

        if (!ActiveCoroutines.ContainsKey(player))
        {
            ActiveCoroutines[player] = Timing.RunCoroutine(VampirismTimerRoutine(player));
            PlayerDisplay playerDisplay = PlayerDisplay.Get(player);
            playerDisplay.ShowHint(new Hint{
                Text = "<b><color=red>Vampirism Activated!</color></b>\nKill to extend your time and gain power!",
            }, 5f);
        }

        base.OnUsedItem(player, item);
    }

    
    public void addextraglow(ushort serial, Transform targ)
    {
        if (ActiveLights.TryGetValue(serial, out var light))
        {
            Mayhem.CustomItems.CustomGlow.Configure(light, targ, GlowColor, 0.7f, 0.5f);
        }
        else
        {
            light = Mayhem.CustomItems.CustomGlow.Create(targ, GlowColor, 0.7f, 0.5f);
        }

        ActiveLights[serial] = light;
    }
    
    private void AddGlow(PlayerDroppingItemEventArgs ev)
    {
        if (Check(ev.Item.Serial))
        {
            var droppedPickup = Pickup.Get(ev.Item.Serial); 
            if (droppedPickup != null && droppedPickup.Base.transform != null)
            {
                addextraglow(droppedPickup.Serial, droppedPickup.Base.transform);
            }
        }
    }

    private void RemoveGlow(PlayerPickedUpItemEventArgs ev)
    {
        if (!Check(ev.Item.Serial) || !ActiveLights.TryGetValue(ev.Item.Serial, out var light)) return;

        light.Destroy();
        ActiveLights.Remove(ev.Item.Serial);
    }
    
    private IEnumerator<float> VampirismTimerRoutine(Player player)
    {
        while (VampirismTime.ContainsKey(player) && VampirismTime[player] > 0)
        {
            yield return Timing.WaitForSeconds(1f);
            
            if (player == null || !player.IsAlive)
            {
                EndVampirism(player);
                yield break;
            }

            VampirismTime[player] -= 1f;
        }

        if (player != null && player.IsAlive)
        {
            player.Health = 1f;
            PlayerDisplay playerDisplay = PlayerDisplay.Get(player);
            playerDisplay.ShowHint(new Hint{
                Text = "<b><color=red>The demon fades... You are left weakened.</color></b>",
            }, 3f);
        }

        EndVampirism(player);
    }

    private void EndVampirism(Player player)
    {
        if (player != null && player.IsAlive)
        {
            player.DisableEffect<MovementBoost>();
        }

        VampirismTime.Remove(player);
        VampirismKills.Remove(player);
        
        if (ActiveCoroutines.TryGetValue(player, out var handle))
        {
            Timing.KillCoroutines(handle);
            ActiveCoroutines.Remove(player);
        }
    }

    private void OnPlayerDying(PlayerDyingEventArgs ev)
    {
        if (ev.Attacker == null || ev.Attacker == ev.Player) return;
        
        foreach (var item in ev.Player.Items)
        {
            if (Check(item.Serial))
            {
                Timing.CallDelayed(0.2f, () => 
                {
                    var droppedPickup = Pickup.Get(item.Serial); 
                    if (droppedPickup != null && droppedPickup.Base.transform != null)
                    {
                        addextraglow(droppedPickup.Serial, droppedPickup.Base.transform);
                    }
                });
            }
        }
        
        if (VampirismTime.ContainsKey(ev.Attacker))
        {
            VampirismKills[ev.Attacker]++;
            VampirismTime[ev.Attacker] += 10f; 
            ev.Attacker.ArtificialHealth += 20f; 
            byte intensity = (byte)Mathf.Clamp(VampirismKills[ev.Attacker] * 4, 0, 100);
            ev.Attacker.EnableEffect<MovementBoost>(intensity);
            
            PlayerDisplay playerDisplay = PlayerDisplay.Get(ev.Attacker);
            playerDisplay.ShowHint(new DynamicHint{
                Text = "<b><color=red>Kill Confirmed!</color></b>\nTimer Extended | AHP +20 | Speed & Crit Increased",
            }, 2f);
        }
    }

    private void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Attacker == null || ev.Attacker == ev.Player) return;

        if (VampirismKills.TryGetValue(ev.Attacker, out int kills))
        {
            float critChance = kills * 0.05f;
            
            if (UnityEngine.Random.value <= critChance)
            {
                if (ev.DamageHandler is FirearmDamageHandler attackerDamageHandler)
                {
                    attackerDamageHandler.Damage *= 2f;
                    PlayerDisplay playerDisplay = PlayerDisplay.Get(ev.Attacker);
                    playerDisplay.ShowHint(new DynamicHint{
                        Text = "<b><color=red>CRITICAL HIT!</color></b>",
                        TargetY = UnityEngine.Random.Range(-200, 201),
                        TargetX = UnityEngine.Random.Range(-200, 201)
                    }, 1f);
                }
            }
        }
    }

    private void OnUpgradingPickup(Scp914ProcessingPickupEventArgs ev)
    {
        if (Check(ev.Pickup.Serial))
        {
            ev.IsAllowed = false;
        }
    }

    private void OnUpgradingInventoryItem(Scp914ProcessingInventoryItemEventArgs ev)
    {
        if (Check(ev.Item.Serial))
        {
            ev.IsAllowed = false;
        }
    }
}
