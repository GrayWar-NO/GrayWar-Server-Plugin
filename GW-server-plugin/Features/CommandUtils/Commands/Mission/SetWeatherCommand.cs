using System.Globalization;
using BepInEx.Configuration;
using Cysharp.Threading.Tasks;
using NuclearOption.ModdingApi;
using PermissionLevel = Com.Graywar.NoServerManager.Proto.PermissionLevel;

namespace GW_server_plugin.Features.CommandUtils.Commands.Mission;

/// <summary>
/// Set weather to specific value
/// </summary>
/// <param name="config"></param>
[AutoCommand]
public class SetWeatherCommand(ConfigFile config) : CommonBehaviourCommand(config)
{
    /// <inheritdoc />
    public override string Name => "setweather";
    
    /// <inheritdoc />
    public override string Description => "set the weather";
    
    /// <inheritdoc />
    public override ChatCommandArgument[] Arguments =>
    [
        new("amount", ChatArgumentType.Float),
        new("changeDuration", ChatArgumentType.Int, true)
    ];
    
    /// <inheritdoc />
    protected override PermissionLevel DefaultPermissionLevel => PermissionLevel.Moderator;
    
    /// <inheritdoc />
    public override UniTask<ChatCommandResult> Execute(string?[] args)
    {
        var weatherFloat = float.Parse(args[0]!, CultureInfo.InvariantCulture);
        int? changeDuration = args.Length > 1 ? int.Parse(args[1]!) : null;
        if (weatherFloat is < 0f or > 1f)
            return UniTask.FromResult(ChatCommandResult.ClientError($"{weatherFloat} is not between 0 and 1"));
        if (changeDuration is < 1)
            return UniTask.FromResult(ChatCommandResult.ClientError($"{changeDuration} is too low, cannot switch in less than 1 second."));
        
        LevelInfo.i.SetWeather(weatherFloat, changeDuration ?? 30);
        return UniTask.FromResult(ChatCommandResult.Ok($"Weather set to {weatherFloat}."));
    }
}