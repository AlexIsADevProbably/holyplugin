using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using LabApi.Events.CustomHandlers;
using Mayhem.CustomItems;
using Mayhem.HarmonyPatches;

namespace Mayhem;

using System;
using LabApi.Features;
using LabApi.Features.Console;
using LabApi.Loader.Features.Plugins.Enums;
using CustomEventHandler.Events;
using Mayhem.Effects;
using Mayhem.Gameplay;

public class Plugin : LabApi.Loader.Features.Plugins.Plugin<Config>
{
    public static Plugin Instance { get; private set; } = null!;
    public override string Name => "Mayhem";
    public override string Author => "alex";
    public override string Description => "Mayhem but I want it my way";
    public override Version Version => new(1, 0, 0);
    public override Version RequiredApiVersion => new(LabApiProperties.CompiledVersion);
    public override LoadPriority Priority => LoadPriority.High;

    private readonly List<CustomItem> _regitems = new();
    private Harmony? _harmony;
    public Events Events { get; } = new();
    public EventsHandler eventlist { get; } = new();
    
    public override void Enable()
    {
        if (Config is null)
            throw new Exception("Config is null!");
        
        if (Config.Debug)
            Logger.Debug("Debug mode enabled.");
            
        Instance = this;
        CustomItemHandler.RegisterEvents();
        RegenAmmoReloadBlocker.Register();
        RegularConsumableEffects.Register();
        ScpMayhemService.Register();
        CustomHandlersManager.RegisterEventsHandler(Events);
        CustomHandlersManager.RegisterEventsHandler(eventlist);
        autoreg();
        _harmony = new Harmony("alex.Mayhem");
        _harmony.PatchAll();
    }

    public override void Disable()
    {
        _harmony?.UnpatchAll("alex.Mayhem");
        _harmony = null;
        ScpMayhemService.Unregister();
        RegularConsumableEffects.Unregister();
        RegenAmmoReloadBlocker.Unregister();
        autounreg();
        CustomItemHandler.UnregisterEvents();
        CustomHandlersManager.UnregisterEventsHandler(Events);
        CustomHandlersManager.UnregisterEventsHandler(eventlist);
        Instance = null!;
    }
    
    private void autoreg()
    {
        Assembly assembly = Assembly.GetExecutingAssembly();
        var items = assembly.GetTypes()
            .Where(type => type.IsClass && 
                           !type.IsAbstract && 
                           type.IsSubclassOf(typeof(CustomItem)));

        foreach (Type type in items)
        {
            try
            {
                if (Activator.CreateInstance(type) is CustomItem itemInstance)
                {
                    CustomItemHandler.RegisterCustomItem(itemInstance);
                    _regitems.Add(itemInstance);
                    if (Config.Debug)
                    {
                        Logger.Info($"reg item {itemInstance.Name}");
                    }
                }
            }
            catch (Exception ex)
            {
                // not good but it should work allrigihtt
            }
        }
    }

    private void autounreg()
    {
        foreach (var item in _regitems)
        {
            CustomItemHandler.UnregisterCustomItem(item);
        }
        
        _regitems.Clear();
    }
}
