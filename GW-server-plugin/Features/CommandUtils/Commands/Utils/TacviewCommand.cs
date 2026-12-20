using BepInEx.Configuration;
using Cysharp.Threading.Tasks;
using NuclearOption.ModdingApi;
using UnityEngine;
using PermissionLevel = Com.Graywar.NoServerManager.Proto.PermissionLevel;

namespace GW_server_plugin.Features.CommandUtils.Commands.Utils;

/// <summary>
/// Tacview options
/// </summary>
/// <param name="config"></param>
[AutoCommand]
public class TacviewCommand(ConfigFile config) : CommonBehaviourCommand(config)
{
    /// <inheritdoc />
    public override string Name => "tacview";
    
    /// <inheritdoc />
    protected override bool DefaultEnable => false;
    
    /// <inheritdoc />
    public override string Description => "Retrieve tacview info, or start/stop recording";
    
    /// <inheritdoc />
    public override ChatCommandArgument[] Arguments =>
    [
        ChatCommandArgument.FromChoices("mode", ["start", "stop"], true)
    ];
    
    /// <inheritdoc />
    protected override PermissionLevel DefaultPermissionLevel => PermissionLevel.Moderator;
    
    /// <inheritdoc />
    public override UniTask<ChatCommandResult> Execute(string?[] args)
    {
        if (args.Length == 0)
        {
            var isRecording = ACMITelemetryManager.IsRecording;
            var filePath = ACMITelemetryManager.CurrentRecordingPath ?? string.Empty;
            var duration = ACMITelemetryManager.IsRecording
                ? Time.time - ACMITelemetryManager.RecordingStartTime
                : 0.0f;
            var result = $"Tacview is {(isRecording ? string.Empty : "not ")} recording\nto path {filePath}";
            if (isRecording)
                result += $"\nfor {duration:0.00} seconds";
            return UniTask.FromResult(ChatCommandResult.Ok(result));
        }
        
        switch (args[0])
        {
            case "start":
                if (ACMITelemetryManager.IsRecording)
                    return UniTask.FromResult(ChatCommandResult.ClientError("Tacview is already recording."));
                if (MissionManager.CurrentMission == null)
                    return UniTask.FromResult(ChatCommandResult.ClientError("Cannot start tacview: no active mission."));
                ACMITelemetryManager.StartRecording();
                return UniTask.FromResult(ChatCommandResult.Ok("Tacview recording started."));
            case "stop":
                if (!ACMITelemetryManager.IsRecording)
                    return UniTask.FromResult(ChatCommandResult.ClientError("Tacview is not recording."));
                ACMITelemetryManager.StopRecording();
                return UniTask.FromResult(ChatCommandResult.Ok("Tacview recording stopped."));
        }
        return UniTask.FromResult(ChatCommandResult.Error(5, "Invalid Tacview command."));
    }
}