using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using JetBrains.Annotations;

namespace NOKW;

/// <summary>
/// Main plugin class for the plugin
/// </summary>
[BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
[BepInDependency(API.PluginInfo.PLUGIN_GUID)]
public class Plugin : BaseUnityPlugin
{
    internal new static ManualLogSource Logger { get; private set; } = null!;
    
    private static Harmony? Harmony { get; set; }
    private static bool IsPatched { get; set; }
    
    internal static readonly Dictionary<ulong, ulong> FamilySharingBorrowers = new();
    
    
    private void Awake()
    {
        Logger = base.Logger;
        
        
        Logger.LogInfo($"Loading {PluginInfo.PLUGIN_NAME} v{PluginInfo.PLUGIN_VERSION}...");
        API.Plugin.OnKill += OnKill;
        // TimeService.Initialize();
        
        
        PatchAll();
    }
    
    private static void PatchAll()
    {
        if (IsPatched)
        {
            Logger.LogWarning("Already patched!");
            return;
        }
        
        Logger.LogDebug("Patching...");
        
        Harmony ??= new Harmony(PluginInfo.PLUGIN_GUID);
        
        try
        {
            Harmony.PatchAll();
            IsPatched = true;
            Logger.LogDebug("Patched!");
        }
        catch (Exception e)
        {
            Logger.LogError($"Aborting server launch: Failed to Harmony patch the game. Error trace:\n{e}");
        }
    }
    
    [UsedImplicitly]
    private void UnpatchSelf()
    {
        if (Harmony == null)
        {
            Logger.LogError("Harmony instance is null!");
            return;
        }
        
        if (!IsPatched)
        {
            Logger.LogWarning("Already unpatched!");
            return;
        }
        
        Logger.LogDebug("Unpatching...");
        
        Harmony.UnpatchSelf();
        IsPatched = false;
        
        Logger.LogDebug("Unpatched!");
    }
    
    private void OnKill(PersistentUnit? killer, PersistentUnit killed, KillType type, string weaponName, bool isTeamkill)
    {
        LocalKillMessage(killer, killed, type, weaponName);
    }
    
    private static void LocalKillMessage(PersistentUnit? killer, PersistentUnit killed, KillType killedType,
        string weaponName)
    {
        var gotKiller = killer != null;
        if (!MessageManager.KillFeedFilter(killedType, killer, killed))
            return;
        var killedColor = MessageManager.ColorFromFaction(killed.GetHQ());
        var verb = killedType.GetVerb(gotKiller);
        if (!gotKiller)
        {
            var message = $"{killed.unitName.AddColor(killedColor)} {verb}";
            SceneSingleton<GameplayUI>.i.KillFeed(message);
        }
        else
        {
            var color2 = MessageManager.ColorFromFaction(killer!.GetHQ());
            var message =
                $"{killer.unitName.AddColor(color2)} {verb} {killed.unitName.AddColor(killedColor)} with {weaponName}";
            SceneSingleton<GameplayUI>.i.KillFeed(message);
        }
    }
}