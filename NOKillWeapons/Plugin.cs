using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace NOKW;

/// <summary>
/// Main plugin class for the plugin
/// </summary>
[BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
[BepInDependency(API.PluginInfo.PLUGIN_GUID)]
public class Plugin : BaseUnityPlugin
{
    private new static ManualLogSource Logger { get; set; } = null!;
    
    private static Harmony? Harmony { get; set; }
    private static bool IsPatched { get; set; }
    
    
    private void Awake()
    {
        Logger = base.Logger;
        
        
        Logger.LogInfo($"Loading {PluginInfo.PLUGIN_NAME} v{PluginInfo.PLUGIN_VERSION}...");
        API.Plugin.OnKill += OnKill;
        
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
    
    private static void OnKill(PersistentUnit? killer, PersistentUnit killed, KillType type, KillCause cause,
        string weaponName, bool _)
    {
        LocalKillMessage(killer, killed, type, cause, weaponName);
    }
    
    private static void LocalKillMessage(
        PersistentUnit? killer,
        PersistentUnit killedPUnit,
        KillType killedType,
        KillCause cause,
        string weaponName)
    {
        if (!MessageManager.KillFeedFilter(killedType, killer, killedPUnit))
            return;
        
        var killedColor = MessageManager.ColorFromFaction(killedPUnit.GetHQ());
        var verb = killedType.GetVerb(killer != null, cause);

        if (killer == null)
        {
            var message = $"{killedPUnit.unitName.AddColor(killedColor)} {verb}";
            SceneSingleton<GameplayUI>.i.KillFeed(message);
            if (!(killedPUnit.unit != null) || killedPUnit.unit.IsLocalPlayer ||
                killedType != KillType.Aircraft)
                return;
            AircraftCrashLogger.i.DisplayCrash(killedPUnit.id);
        }
        else
        {
            var killed = MessageManager.ColorFromFaction(killer.GetHQ());
            var message =
                $"{killer.unitName.AddColor(killed)} {verb} {killedPUnit.unitName.AddColor(killedColor)} with {weaponName}";
            SceneSingleton<GameplayUI>.i.KillFeed(message);
        }
    }
}