using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Logging;
using Com.Graywar.NoServerManager.Proto;
using Cysharp.Threading.Tasks;
using Google.Protobuf.WellKnownTypes;
using GW_server_plugin.Events;
using GW_server_plugin.Features;
using GW_server_plugin.Features.CommandUtils;
using GW_server_plugin.Features.Protobuf_IPC;
using GW_server_plugin.Features.Voting;
using GW_server_plugin.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using NuclearOption.ModdingApi;
using NuclearOption.Networking;
using Steamworks;
using PermissionLevel = Com.Graywar.NoServerManager.Proto.PermissionLevel;
using NOKW.API;

namespace GW_server_plugin;

/// <summary>
/// Main plugin class
/// </summary>
[BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
[BepInDependency(NOKW.API.PluginInfo.PLUGIN_GUID)]
public class GwServerPlugin : BaseUnityPlugin
{
    internal static readonly CancellationTokenSource shutdownCts = new();
    
    internal static GwServerPlugin Instance { get; private set; } = null!;
    
    internal new static ManualLogSource Logger { get; private set; } = null!;
    
    internal static WeatherRandomizer WeatherRandomizer { get; private set; } = null!;

    private static MissionBalanceService MissionBalance { get; set; } = null!;

    internal static WarnService WarnService { get; private set; } = null!;
    
    private static Harmony? Harmony { get; set; }
    private static bool IsPatched { get; set; }
    
    internal static GrpcClientManager GrpcMgr = null!;
    
    
    private void Awake()
    {
        Instance = this;
        Logger = base.Logger;
        
        PluginConfig.InitSettings(Config);
        
        WarnService = new WarnService(Config);
        Logger.LogInfo("Loaded WarnService");
        
        WeatherRandomizer = new WeatherRandomizer(Config);
        Logger.LogInfo("Loaded WeatherRandomizer");

        MissionBalance = new MissionBalanceService(Config);
        Logger.LogInfo("Loaded MissionBalanceService");
        
        RestartService.Initialize(Config);
        Logger.LogInfo("Initialized RestartService");
        
        RankCatchUpService.Initialize(Config);
        Logger.LogInfo("Initialized RankCatchUpService");
        
        VoteManager.Initialize(Config);
        Logger.LogInfo("Initialized VoteManager");
        
        Logger.LogInfo($"Loading {PluginInfo.PLUGIN_NAME} v{PluginInfo.PLUGIN_VERSION}...");
        
        PatchAll();
        
        Plugin.OnPlayerTeamkill += OnPlayerTeamkill;
        Plugin.OnTeamkill += OnTeamkill;
        Plugin.OnKill += OnKill;
        
        // Load all Commands (Inheritors of PermissionConfigurableCommand) using Reflection.
        {
            var assembly = Assembly.GetExecutingAssembly();

            var commandTypes = assembly.GetTypes()
                .Where(t => t.IsClass
                            && !t.IsAbstract
                            && t.IsSubclassOf(typeof(ConfigurableCommand))
                            && !Attribute.IsDefined(t, typeof(DynamicCommandAttribute)));

            foreach (var type in commandTypes)
            {
                Logger.LogDebug($"Starting load for command type {type.Name}");
                try
                {
                    var commandInstance = (ConfigurableCommand)Activator.CreateInstance(type, Config);
                    
                    if (!commandInstance.Enable) continue;
                    CommandService.RegisterCommand(commandInstance);
                    
                    Logger.LogInfo($"Loaded command {type.Name}");
                }
                catch (TargetInvocationException ex)
                {
                    Logger.LogError(ex.InnerException != null
                        ? $"Failed to load command {type.Name}: {ex.InnerException.Message}\n{ex.InnerException.StackTrace}"
                        : $"Failed to load command {type.Name}: {ex.Message}\n{ex.StackTrace}");
                }
                catch (Exception ex)
                {
                    Logger.LogError($"Failed to load command {type.Name}: {ex.Message}\n{ex.StackTrace}");
                }
            }
        }
        
        PlayerEvents.PlayerJoinedFaction += OnPlayerJoinFaction;
        PlayerEvents.PlayerJoinedFaction += (_, _) => MissionBalance.CheckAndApplyBalance();
        
        PlayerHandle.PlayerJoined += OnHandlePlayerJoin;
        PlayerHandle.PlayerJoined += PlayerIdentificationService.AddPlayer;
        PlayerHandle.PlayerJoined += _ => RestartService.CancelRestart();
        PlayerHandle.PlayerJoined += MissionBalanceService.OnPlayerJoin;

        PlayerHandle.PlayerLeft += LogPlayerLeft;
        PlayerHandle.PlayerLeft += handle => PlayerIdentificationService.RemovePlayer(handle.PlayerIndex);
        PlayerHandle.PlayerLeft += _ => MissionBalance.CheckAndApplyBalance();
        
        PlayerHandle.PlayersCleared += PlayerIdentificationService.Clear;
        
        MissionEvents.MissionLoaded += m => MissionBalance.OnMissionLoad(m);
        MissionEvents.MissionLoaded += _ => VoteManager.RemoveInhibit(MissionService.VoteInhibitionReason);
        
        MissionEvents.MissionEnded += _ => VoteManager.Inhibit(MissionService.VoteInhibitionReason);

        TimeEvents.Every10Minutes += BroadcastService.SendBroadcast;
        
        TimeEvents.Every30Minutes += RestartService.AutoRestart;
        
        TimeService.Initialize();
        do
        {
            try
            {
                GrpcMgr = new GrpcClientManager(Config);
                if (GrpcMgr.Client == null)
                {
                    Logger.LogInfo("gRPC manager did not initialize: is disabled.");
                    break;
                }
                var modList = GrpcMgr.Client.getStaffList(new Empty())!;
                PluginConfig.UpdateModList(modList);

                var bans = GrpcMgr.Client.GetBanList(new Empty()).Bans
                    .Select(ban => (id: new CSteamID(ban.SteamID), reason: ban.Reason));

                _ = UpdateBanListWhenReadyAsync(bans);
                
                Logger.LogInfo("gRPC interface started!");
            }
            catch (Exception e)
            {
                Logger.LogError($"Failed to initialize GrpcClientManager: {e}\n{e.StackTrace}");
            }
        } while (false); // Do - while false block is used to have a clean way to exit the try block directly.
        
        _ = CommandService.ExecuteConsoleCommand("ban", ["76561198030369393", "test"], PermissionLevel.Owner);    
    }
    
    private void OnApplicationQuit()
    {
        Logger.LogInfo("Application quitting, shutting down.");
        shutdownCts.Cancel();
        shutdownCts.Dispose();
    }
    
    private static async Task UpdateBanListWhenReadyAsync(IEnumerable<(CSteamID id, string reason)> bans)
    {
        while (Globals.NetworkManagerNuclearOptionInstance == null ||
               Globals.DedicatedServerManagerInstance == null)
        {
            await Task.Delay(1000);
        }
        
        AllowBanListUtils.ReplaceWithNewData(
            Globals.NetworkManagerNuclearOptionInstance.Authenticator.BanList,
            Globals.DedicatedServerManagerInstance.Config.BanListPaths[0],
            bans.ToList()
        );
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
    
    
    private static void OnHandlePlayerJoin(PlayerHandle handle)
    {
        if (StaffSlotService.IsSlotStaff(Globals.DedicatedServerManagerInstance.RealPlayerCount()) && !PlayerUtils.IsStaff(handle))
        {
            Globals
                .NetworkManagerNuclearOptionInstance
                .KickPlayerAsync(
                    handle.player,
                    $"This slot is reserved for staff. The max capacity is {Globals.DedicatedServerManagerInstance.Config.MaxPlayers}.",
                    false)
                .Forget();
            return;
        }
        _ = UpdateNameAndLogJoin(handle.player, DateTime.UtcNow);
        
        var pl = PermissionLevelUtils.GetPlayerPermissionLevel(handle.player);
        handle.SetPermissionLevel(PermissionLevelUtils.ProtoToShockfrontPermissionLevel(pl));

        if (PlayerUtils.IsStaff(handle) && PluginConfig.UseStaffTag!.Value)
            handle.SetServerTag(PluginConfig.StaffTag!.Value);

        // Start Autorestart timer only when first player joins
        if (PlayerUtils.GetPlayerCount() == 1)
        {
            RestartService.ResetAutoRestart();
        }

    }

    private static void LogPlayerLeft(PlayerHandle handle)
    {
        var player = handle.GetInternalPlayer();
        var logName = player.GetLogName();
        
        Logger.LogInfo($"{logName} : {player.SteamID} - left the game");
        VoteManager.Session?.RemoveVoter(player);

        var log = new JoinLeaveLog
        {
            SteamID = player.SteamID,
            IsOn = false,
            Name = logName,
            Time = DateTime.UtcNow.ToTimestamp(),
            Score = (float)Math.Round(player.PlayerScore, 2)
        };
        GrpcMgr.Client?.SendPlayerActivityAsync(log);
        RestartService.CheckIfNoPlayers();
    }

    private static async UniTask UpdateNameAndLogJoin(Player player, DateTime joinedAt)
    {
        var steamId = player.SteamID;
        var playerName = await player.FetchPlayerName();

        Logger.LogInfo($"{playerName.RawSteamName} : {steamId} - joined the game");
        var log = new JoinLeaveLog
        {
            SteamID = steamId,
            IsOn = true,
            Name = playerName.RawSteamName ?? "",
            Time = joinedAt.ToTimestamp()
        };
        GrpcMgr.Client?.SendPlayerActivityAsync(log);
    }

    // ReSharper disable once InconsistentNaming
    private static void OnPlayerJoinFaction(Player player, FactionHQ HQ)
    {
        Logger.LogInfo($"{player.SteamID} joined {HQ.faction.factionName}");
        var log = new FactionLog
        {
            SteamID = player.SteamID,
            Faction = HQ.faction.name
        };
        GrpcMgr.Client?.SendPlayerJoinFacAsync(log);
    }
    
    private static string GetUnitName(PersistentUnit unit)
    {
        string output;
        if (unit.player != null && unit.unitName.LastIndexOf('[') != -1)
        {
            var s = unit.unitName;
            output = s.Substring(s.LastIndexOf('[') + 1, s.LastIndexOf(']') - (s.LastIndexOf('[') + 1));
        }
        else output = unit.unitName;
        
        return output;
    }
    
    private static void OnPlayerTeamkill(Aircraft killer, Aircraft killed, string weaponName)
    {
        OnTeamkill(killer.Player, killed.unitName, weaponName);
    }
    
    private static void OnTeamkill(Aircraft killer, PersistentUnit killed, string weaponName)
    {
        OnTeamkill(killer.Player, GetUnitName(killed), weaponName);
    }
    
    private static void OnTeamkill(Player killer, string killedName, string weaponName)
    {
        if (!PluginConfig.EnableTeamDamageAutoWarning!.Value) return;
        if (!PluginConfig.WarnStaff!.Value && PlayerUtils.IsStaff(killer)) return;
        var reason = $"Teamkilled player {killedName} with weapon {weaponName}";
        WarnService.AddWarn(killer.SteamID, reason);
    }
    
    
    private static void OnKill(PersistentUnit? killer, PersistentUnit killed, KillType _, KillCause __, string weapon, bool isTeamkill)
    {
        var killedName = GetUnitName(killed);
        
        var killerName = killer != null ?  GetUnitName(killer) : null;
        
        var log = new KillLog
        {
            Weapon = weapon,
            KilledUnit = killedName,
            Time = DateTime.UtcNow.ToTimestamp()
        };
        if (killerName != null) log.KillerUnit = killerName;
        if (killer?.player?.SteamID != null) log.Killer = killer.player.SteamID;
        if (killed.player?.SteamID != null) log.Killed = killed.player.SteamID;
        
        if (isTeamkill)
            GrpcMgr.Client?.SendTeamKillAsync(log);
        else
            GrpcMgr.Client?.SendKillAsync(log);
    }
}
