using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using JetBrains.Annotations;
using NOKW.API.KillsLogging;
using NuclearOption.Networking;

namespace NOKW.API;

/// <inheritdoc />
[BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
public class Plugin: BaseUnityPlugin
{
    private static Harmony? Harmony { get; set; }
    private static bool IsPatched { get; set; }

    internal static Action<Aircraft, Aircraft, string>? OnPlayerTeamkillBacking;
    
    /// <summary>
    ///     This action is triggered when a player is teamkilled
    /// </summary>
    public static event Action<Aircraft, Aircraft, string> OnPlayerTeamkill
    {
        add => OnPlayerTeamkillBacking += value;
        remove => OnPlayerTeamkillBacking -= value;
    }

    internal static Action<Aircraft, PersistentUnit, string>? OnTeamkillBacking;
    
    /// <summary>
    ///     This action is triggered when anything is teamkilled
    ///     Args are: Killer, killed name, killed steamID, weapon name
    /// </summary>
    public static event Action<Aircraft, PersistentUnit, string> OnTeamkill
    {
        add => OnTeamkillBacking += value;
        remove => OnTeamkillBacking -= value;
    }

    internal static Action<PersistentUnit?, PersistentUnit, KillType, string, bool>? OnKillBacking;
    
    /// <summary>
    ///     This action is triggered when anything is teamkilled
    ///     Args are: Killer, Killed, kill type, weapon name,is teamkill.
    /// </summary>
    public static event Action<PersistentUnit?, PersistentUnit, KillType, string, bool> OnKill
    {
        add => OnKillBacking += value;
        remove => OnKillBacking -= value;
    }
    
    internal new static ManualLogSource Logger { get; private set; } = null!;

    /// <summary>
    /// Weapon type storage for weapon kill detection.
    /// </summary>
    public static readonly UnitWeaponLogStorage WeaponStorage = new();
    
    /// <summary>
    /// Weapon name storage for shockwaves.
    /// </summary>
    public static readonly ShockwaveWeaponTypeStorage ShockwaveWeaponStorage = new();
    
    private void Awake()
    {
        Logger = base.Logger;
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
}