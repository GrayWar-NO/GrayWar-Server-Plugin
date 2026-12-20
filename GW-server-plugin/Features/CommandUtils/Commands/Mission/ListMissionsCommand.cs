using System.Linq;
using BepInEx.Configuration;
using Cysharp.Threading.Tasks;
using NuclearOption.ModdingApi;
using PermissionLevel = Com.Graywar.NoServerManager.Proto.PermissionLevel;

namespace GW_server_plugin.Features.CommandUtils.Commands.Mission;

/// <summary>
///     Command to list missions on the server
/// </summary>
[AutoCommand]
public sealed class ListMissionsCommand : CommonBehaviourCommand
{
    private readonly ConfigEntry<int> _pageSizeConfig;
    
    /// <summary>
    ///     Main constructor for <see cref="ListMissionsCommand"/>
    /// </summary>
    /// <param name="config"></param>
    public ListMissionsCommand(ConfigFile config) : base(config)
    {
        _pageSizeConfig = config.Bind(CommandConfigSection, "Page size", 7,
            new ConfigDescription("Max. size of a page of displayed missions", new AcceptableValueRange<uint>(1, 10)));
    }
    
    /// <inheritdoc />
    public override ChatCommandArgument[] Arguments =>
    [
        new("page", ChatArgumentType.Int, true)
    ];
    
    /// <inheritdoc />
    protected override PermissionLevel DefaultPermissionLevel => PermissionLevel.Everyone;
    
    /// <inheritdoc />
    public override UniTask<ChatCommandResult> Execute(string?[] args)
    {
        var missions = MissionService.GetAllAvailableMissionOptions();
        if (missions.Length == 0) return UniTask.FromResult(ChatCommandResult.Ok("No available missions")!);
        if (args.Length == 0 || !int.TryParse(args[0], out var pageNumber))
            pageNumber = 0;
        
        var missionSubset = missions.Skip(pageNumber * _pageSizeConfig.Value).Take(_pageSizeConfig.Value).ToArray();
        
        var response = "Available missions:\n";
        for (var i = 0; i < missionSubset.Length; i++)
        {
            var name = missionSubset[i].Key.TryGetKey(out var key) ? key.Name : missionSubset[i].Key.Name;
            response += $"[{i}] {name}\n";
        }
        
        return UniTask.FromResult(ChatCommandResult.Ok(response));
    }
    
    /// <inheritdoc />
    public override string Name => "missions";
    
    /// <inheritdoc />
    public override string Description => "List all currently available missions";
}