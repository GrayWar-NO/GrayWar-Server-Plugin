using System.Linq;
using BepInEx.Configuration;
using NuclearOption.ModdingApi;
using NuclearOption.SavedMission;

namespace GW_server_plugin.Features;

internal class MissionBalanceService
{
    private readonly ConfigEntry<int> _maxFactionPlayerCountDiff;
    private ConfigEntry<bool> _enable;
    
    internal MissionBalanceService(ConfigFile config)
    {
        _enable = config.Bind("Mission Balance", "Enable", true);
        _maxFactionPlayerCountDiff =
            config.Bind("Mission Balance", "Max faction player count difference", 2);
    }
    
    private bool _isCurrentMissionPvE;
    
    internal void CheckAndApplyBalance()
    {
        if (_isCurrentMissionPvE) return;
        if (!_enable.Value) return;
        
        var factionMinPlayers = MissionManager.CurrentMission.factions
            .Select(faction => faction.FactionHQ.GetPlayers(false).Count).Min();
        foreach (var faction in MissionManager.CurrentMission.factions)
        {
            var count = faction.FactionHQ.GetPlayers(false).Count;
            var limit = factionMinPlayers + _maxFactionPlayerCountDiff.Value; 
            
            var shouldPreventJoin = count >= limit;
            if (faction.FactionHQ.NetworkpreventJoin != shouldPreventJoin)
            {
                faction.FactionHQ.NetworkpreventJoin = shouldPreventJoin;

                ChatUtils.SendChatMessageAsServer(
                    shouldPreventJoin
                        ? $"{faction.factionName} is no longer joinable for balance reasons."
                        : $"{faction.factionName} can be joined again!",
                    false);
            }
            
            GwServerPlugin.Logger.LogDebug($"Can join {faction.factionName}: {!faction.FactionHQ.NetworkpreventJoin}");
        }
    }

    internal static void OnPlayerJoin(PlayerHandle handle)
    {
        var player = handle.GetInternalPlayer();
        var saveData = player.GetAuthData().SaveData;
        if (saveData == null || saveData.Faction == null) return;
        if (player.HQ == saveData.Faction) return;
        player.HQ = saveData.Faction;
        player.HQ.AddPlayer(player);
        player.HQ.RequestTrackingStates(player);
    }

    internal void OnMissionLoad(Mission mission)
    {
        var c = mission.factions.Count(fac => !fac.preventJoin);
        _isCurrentMissionPvE = c <= 1;
    }
    
}