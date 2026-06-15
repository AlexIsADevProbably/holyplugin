using System.Collections.Generic;
using HintServiceMeow.Core.Enum;
using HintServiceMeow.Core.Utilities;
using Mayhem.Utilities;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.CustomHandlers;
using LabApi.Features.Wrappers;
using PlayerRoles;
using Hint = HintServiceMeow.Core.Models.Hints.Hint;
using System.Linq;
using HintServiceMeow.Core.Extension;
using HintServiceMeow.UI.Utilities;
using MEC;
using PlayerRoles.PlayableScps.Scp079;
using PlayerRoles.Spectating;
using UnityEngine;

namespace Mayhem;

public class EventsHandler : CustomEventsHandler
{
    private CoroutineHandle _scpListCoroutine;
    private CoroutineHandle _effectsListCoroutine;
    
    private readonly Dictionary<Player, Hint> _activeHints = new();
    private readonly Dictionary<Player, Hint> _activeWatermarks = new();
    private readonly Dictionary<Player, Hint> _activeEffectHints = new();
    
    private string jsToMakeSure = string.Empty;
    private readonly Dictionary<Player, string> _lastEffectText = new();
    
    private static string _watermarkText = "<u><color=#90EE90>A</color><color=#95EFE5>l</color><color=#9AEFD9>e</color><color=#9FF0CE>x</color><color=#A4F0C3>'</color><color=#A9F1B8>s</color> <color=#AEF1AD>D</color><color=#B3F2A2>e</color><color=#B8F297>v</color> <color=#BDF38C>S</color><color=#C2F381>e</color><color=#C7F476>r</color><color=#CCF46B>v</color><color=#D1F560>e</color><color=#D6F555>r</color></u>";

    private readonly HashSet<string> _badEffects = new()
    {
        "Asphyxiated", "Bleeding", "Blinded", "Burned", "Concussed", "Corroding", 
        "Deafened", "Decontaminating", "Ensnared", "Exhausted", "Flashed", 
        "Hemorrhage", "Hypothermia", "Poisoned", "SeveredHands", "SinkHole", 
        "Stained", "CardiacArrest", "AmnesiaItems", "AmnesiaVision", "PocketCorroding"
    };

    private readonly HashSet<string> _neutralEffects = new()
    {
        "Scp207", "AntiScp207", "Scp1853" 
    };

    public override void OnPlayerJoined(PlayerJoinedEventArgs ev)
    {
        if (_activeWatermarks.ContainsKey(ev.Player)) return;
        string gradientText = Utilities.TextUtility.ApplyGradient("Alex's Dev Server", "#CB75FF", "#7DB3FF");
        _watermarkText = $"<u>{gradientText}</u>";
        Hint wm = new Hint { Text = _watermarkText, FontSize = 20, Alignment = HintAlignment.Center, YCoordinate = 1065f };
        _activeWatermarks[ev.Player] = wm;
        PlayerDisplay.Get(ev.Player).AddHint(wm);
    }

    public override void OnPlayerLeft(PlayerLeftEventArgs ev)
    {
        _activeHints.Remove(ev.Player);
        _activeWatermarks.Remove(ev.Player);
        _activeEffectHints.Remove(ev.Player);
        _lastEffectText.Remove(ev.Player);
    }

    public override void OnServerRoundStarted()
    {
        _activeHints.Clear();
        _activeEffectHints.Clear();
        _lastEffectText.Clear();
        jsToMakeSure = string.Empty;
        
        Timing.KillCoroutines(_scpListCoroutine, _effectsListCoroutine);
        _scpListCoroutine = Timing.RunCoroutine(scplistMain());
        _effectsListCoroutine = Timing.RunCoroutine(effectsListMain());
    }

    private IEnumerator<float> scplistMain()
    {
        while (Round.IsRoundStarted)
        {
            List<Player> scps = Player.List.Where(p => p.Role.GetTeam() == Team.SCPs).ToList();
            int zomboblies = scps.Count(x => x.Role == RoleTypeId.Scp0492);
            int generators = Generator.List.Count(x => x.Engaged);

            string currtexxt = "<color=red><u>SCP List:</u></color>\n";
            foreach (Player p in scps)
            {
                if (p.Role == RoleTypeId.Scp0492) continue;

                string stats = (p.Role == RoleTypeId.Scp079 && p.RoleBase is Scp079Role pc && pc.SubroutineModule.TryGetSubroutine(out Scp079TierManager tier))
                    ? $"{generators}/3 | T{tier.AccessTierLevel}"
                    : $"{(int)System.Math.Round(p.Health)} HP";

                string extraInfo = (p.Role == RoleTypeId.Scp049 && zomboblies > 0) ? $" | {zomboblies} Zombies" : "";
                currtexxt += $"<color=red>{p.Role.ToString().Replace("Scp", "SCP-")} ({stats}{extraInfo})</color>\n";
            }

            if (currtexxt != jsToMakeSure)
            {
                jsToMakeSure = currtexxt;
                foreach (Player p in scps)
                {
                    if (!_activeHints.TryGetValue(p, out Hint h))
                    {
                        h = new Hint { Text = currtexxt, FontSize = 20, Alignment = HintAlignment.Right, YCoordinate = 150f };
                        _activeHints[p] = h;
                        p.AddHint(h);
                    }
                    else h.Text = currtexxt;
                }
            }

            var toRemove = _activeHints.Keys.Where(p => !scps.Contains(p)).ToList();
            foreach (var p in toRemove)
            {
                if (p != null && _activeHints.TryGetValue(p, out Hint h))
                    p.RemoveHint(h);
                _activeHints.Remove(p);
            }

            yield return Timing.WaitForSeconds(1.0f);
        }
    }

    private IEnumerator<float> effectsListMain()
    {
        while (Round.IsRoundStarted)
        {
            foreach (Player p in Player.List)
            {
                Player targetPlayer = null;

                if (p.IsAlive)
                {
                    targetPlayer = p;
                }

                else if (p.RoleBase is SpectatorRole specRole && specRole.SyncedSpectatedNetId != null)
                {
                    targetPlayer = Player.Get(specRole.SyncedSpectatedNetId);
                }

                string effectListStr = "";
                bool hasEffects = false;

                if (targetPlayer != null && targetPlayer.IsAlive)
                {
                    foreach (var effect in targetPlayer.ReferenceHub.playerEffectsController.AllEffects)
                    {
                        if (effect.Intensity == 0) continue;

                        hasEffects = true;
                        string name = effect.GetType().Name;
                        string displayName = name;
                        string intensityStr = "";
  
                        string color;
                        if (_badEffects.Contains(name))
                        {
                            color = "#ff6666";
                        }
                        else if (_neutralEffects.Contains(name))
                        {
                            color = "#ff69b4";
                        }
                        else
                        {
                            color = "#66ff66"; 
                        }

                        switch (name)
                        {
                            case "MovementBoost":
                                displayName = "Speed Boost";
                                intensityStr = $" +{effect.Intensity}%";
                                break;
                            case "Scp207":
                                displayName = "SCP-207";
                                if (effect.Intensity > 1) intensityStr = $" (x{effect.Intensity})";
                                break;
                            case "AntiScp207":
                                displayName = "Anti SCP-207";
                                if (effect.Intensity > 1) intensityStr = $" (x{effect.Intensity})";
                                break;
                            case "Scp1853":
                                displayName = "SCP-1853";
                                if (effect.Intensity > 1) intensityStr = $" (x{effect.Intensity})";
                                break;
                            default:
                                if (effect.Intensity > 1) intensityStr = $" (x{effect.Intensity})";
                                break;
                        }
                        
                        string timeStr = effect.TimeLeft > 0 ? $" ({Mathf.CeilToInt(effect.TimeLeft)}s)" : "";

                        effectListStr += $"<color={color}>{displayName}{intensityStr}{timeStr}</color>\n";
                    }
                    
                    foreach (var provider in CustomEffectDisplay.Providers)
                    {
                        string customEffect = provider(targetPlayer);
                        if (!string.IsNullOrEmpty(customEffect))
                        {
                            hasEffects = true;
                            effectListStr += customEffect + "\n";
                        }
                    }

                    if (hasEffects)
                    {
                        string headerText ="Active Effects";
                        effectListStr = $"<b><color=#d3d3d3><u>{headerText}:</u></color></b>\n" + effectListStr;
                    }
                }
                
                if (!_lastEffectText.TryGetValue(p, out string lastText) || lastText != effectListStr)
                {
                    _lastEffectText[p] = effectListStr;

                    if (string.IsNullOrEmpty(effectListStr))
                    {
                        if (_activeEffectHints.TryGetValue(p, out Hint h))
                        {
                            p.RemoveHint(h); 
                            _activeEffectHints.Remove(p);
                        }
                    }
                    else
                    {
                        if (!_activeEffectHints.TryGetValue(p, out Hint h))
                        {
                            h = new Hint { Text = effectListStr, FontSize = 18, Alignment = HintAlignment.Left, YCoordinate = 300f };
                            _activeEffectHints[p] = h;
                            p.AddHint(h); 
                        }
                        else
                        {
                            p.RemoveHint(h);
                            h.Text = effectListStr;
                            p.AddHint(h);
                        }
                    }
                }
            }

            yield return Timing.WaitForSeconds(1.0f);
        }
    }
}