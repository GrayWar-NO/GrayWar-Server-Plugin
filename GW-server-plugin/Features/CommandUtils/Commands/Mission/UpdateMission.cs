using System;
using BepInEx.Configuration;
using Cysharp.Threading.Tasks;
using NuclearOption.DedicatedServer;
using NuclearOption.ModdingApi;
using NuclearOption.Workshop;
using Steamworks;
using PermissionLevel = Com.Graywar.NoServerManager.Proto.PermissionLevel;

namespace GW_server_plugin.Features.CommandUtils.Commands.Mission;

/// <summary>
/// Command to add a workshop mission to the server.
/// </summary>
/// <param name="config"></param>
[AutoCommand]
public class UpdateMission(ConfigFile config) : CommonBehaviourCommand(config)
{
    /// <inheritdoc />
    public override string Name => "updateMission";
    
    
    /// <inheritdoc />
    public override string Description =>
        "Updates a workshop mission data from the steam workshop";
    
    /// <inheritdoc />
    public override ChatCommandArgument[] Arguments =>
    [
        new("MissionId", ChatArgumentType.Int),
    ];
    
    /// <inheritdoc />
    public override async UniTask<ChatCommandResult> Execute(string?[] args)
    {
        var missionId = int.Parse(args[0]!);
        if (missionId < 0) return ChatCommandResult.ClientError("invalid mission id");
        var missions = MissionService.GetAllAvailableMissionOptions();
        if (missionId >= missions.Length)
            return ChatCommandResult.ClientError("MissionId must be less than the number of available missions");
        var mission = missions[missionId];
        if (mission.Key.Group != "Workshop")
            return ChatCommandResult.ClientError($"Mission {mission.Key.Name} is not a workshop mission.");
        try
        {
            var downloadResult =
                await SteamWorkshop.DownloadItemServer(new PublishedFileId_t(ulong.Parse(mission.Key.Name)));
            if (!downloadResult) return ChatCommandResult.ClientError("Failed to download workshop item");
        }
        catch (Exception ex)
        {
            return ChatCommandResult.Error(1, $"Failed to download workshop item: {ex.Message}");
        }
        
        return !mission.Key.TryGetKey(out var key)
            ? ChatCommandResult.ClientError($"{mission.Key.Name} is not a valid workshopID")
            : ChatCommandResult.Ok($"Updated mission {key.Name} from Steam successfully.");
    }
    
    /// <inheritdoc />
    protected override PermissionLevel DefaultPermissionLevel => PermissionLevel.Moderator;
}