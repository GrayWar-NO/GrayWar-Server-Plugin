using System.Collections.Generic;
using System.Linq;
using NuclearOption.Networking;
using UnityEngine;

namespace NOKW.API.KillsLogging;

/// <summary>
/// Unit extensions for weapon logging.
/// </summary>
public static class WeaponLoggingExtensions
{
    /// <summary>
    /// Records damage on a unit.
    /// </summary>
    /// <param name="unit"></param>
    /// <param name="lastDamagedBy"></param>
    /// <param name="damageAmount"></param>
    /// <param name="weaponName"></param>
    // ReSharper disable once ConvertToExtensionBlock
    public static void RecordDamage(
        this Unit? unit,
        PersistentID lastDamagedBy,
        float damageAmount,
        string weaponName)
    {
        if (unit == null)
        {
            Plugin.Logger.LogError("Unit is null in recordDamage!");
            return;
        }
        
        UnitPatch.OriginalRecordDamage(unit, lastDamagedBy, damageAmount);
        
        var state = Plugin.WeaponStorage.Get(unit);
        var weaponCredit = state.WeaponCredit;
        
        if (!weaponCredit.TryGetValue(lastDamagedBy, out var existingDamageCredit))
        {
            existingDamageCredit = new Dictionary<string, float>
            {
                [weaponName] = damageAmount
            };
        }
        else
        {
            existingDamageCredit[weaponName] =
                existingDamageCredit.TryGetValue(weaponName, out var current)
                    ? current + damageAmount
                    : damageAmount;
        }
        
        weaponCredit[lastDamagedBy] = existingDamageCredit;
    }
    
    /// <summary>
    /// Unit.ReportKilled implementation that takes the weapon logging into account.
    /// </summary>
    public static void ReportKilled(this Unit unit, KillCause cause)
    {
        if (!UnitRegistry.TryGetPersistentUnit(unit.persistentID, out var killedPUnit))
            return;
        // ReSharper disable once InconsistentNaming
        var killedHQ = killedPUnit.GetHQ();
        var killerDamage = 0.0f;
        var totalReceivedDamage = 0.0f;
        
        // START ADDED CODE
        var state = Plugin.WeaponStorage.Get(unit);
        var weaponCredit = state.WeaponCredit;
        // END ADDED CODE
        
        var killerID = PersistentID.None;
        if (unit.damageCredit != null)
        {
            totalReceivedDamage += unit.damageCredit.Sum(keyValuePair => keyValuePair.Value);
            
            var damageDealerPlayers = new Dictionary<Player, float>();
            foreach (var receivedDamage in unit.damageCredit)
            {
                if (!UnitRegistry.TryGetPersistentUnit(receivedDamage.Key, out var damageDealerUnit)) continue;
                var dealtDamageProportion = receivedDamage.Value / totalReceivedDamage;
                if (!(dealtDamageProportion >= 0.009999999776482582))
                    continue; // process only if dealt damage is significant (over 1%)
                if (receivedDamage.Value >= (double)killerDamage)
                {
                    // Update max damage dealer (killer)
                    killerDamage = receivedDamage.Value;
                    killerID = receivedDamage.Key;
                }
                
                var damageDealerHq = damageDealerUnit.GetHQ();
                if (killedHQ == damageDealerHq || killedHQ == null) continue;
                
                var score = Mathf.Sqrt(killedPUnit.definition.value) * dealtDamageProportion;
                var reward = score * damageDealerHq.killReward;
                damageDealerHq.AddScore(score);
                damageDealerHq.AddFunds(reward * damageDealerHq.playerTaxRate);
                if (damageDealerUnit.player == null) continue;
                
                // add player to dict of damage dealer players
                if (!damageDealerPlayers.ContainsKey(damageDealerUnit.player))
                    damageDealerPlayers.Add(damageDealerUnit.player, 0.0f);
                damageDealerPlayers[damageDealerUnit.player] += dealtDamageProportion;
            }
            
            foreach (var damageDealer in damageDealerPlayers)
                damageDealer.Key.HQ.ReportKillAction(damageDealer.Key, unit, damageDealer.Value);
        }
        
        // START CHANGED CODE
        var killedAircraft = unit as Aircraft;
        
        UnitRegistry.TryGetUnit(killerID, out var killerUnit);
        UnitRegistry.TryGetPersistentUnit(killerID, out var killerPUnit);
        // END CHANGED CODE
        
        // START ADDED CODE 
        Aircraft? killerAircraft;
        if (killerUnit is Aircraft ka)
            killerAircraft = ka;
        else
            killerAircraft = null;
        
        KeyValuePair<string, float>? killerWeapon;
        string killerWeaponName;
        
        if (!weaponCredit.TryGetValue(killerID, out var killerAircraftWeapons))
            killerWeaponName = cause == KillCause.Flood ? "Flood" : "UNKNOWN"; // Got no weapons thingies
        else
        {
            killerWeapon = killerAircraftWeapons.FirstOrDefault();
            foreach (var kvp in killerAircraftWeapons.Where(kvp => kvp.Value > killerWeapon.Value.Value))
                killerWeapon = kvp;
            killerWeaponName = killerWeapon?.Key ?? "";
        }
        
        var killedName = GetName(killedPUnit);
        var killerName = killerPUnit == null ? null : GetName(killerPUnit);
        
        Plugin.Logger.LogDebug($"An {killedName} was killed by {killerName} with weapon {killerWeaponName}");
        // END ADDED CODE
        
        bool isTeamkill;
        // START CHANGED CODE
        if (killerAircraft?.Player != null &&
            totalReceivedDamage > 1.0 &&
            killerAircraft.NetworkHQ == unit.NetworkHQ)
        {
            // KillCause cannot be Flood because the killer is not None.
            // Flood kills are not assigned to whoever killed the dam.
            isTeamkill = true;
            if (killedAircraft?.Player != null)
            {
                // Player on player teamkill
                var amount = killedAircraft.definition.value + killedAircraft.weaponManager.GetCurrentValue(true);
                killerAircraft.Player.AddScore(-Mathf.Sqrt(killedAircraft.definition.value));
                killerAircraft.Player.AddAllocation(-amount);
                killedAircraft.Player.AddAllocation(amount);
                Plugin.OnPlayerTeamkillBacking?.Invoke(killerAircraft, killedAircraft, killerWeaponName);
            }
            else
                // Player - anything teamkill
                Plugin.OnTeamkillBacking?.Invoke(killerAircraft, killedPUnit, killerWeaponName);
        }
        else isTeamkill = false;
        // END CHANGED CODE
        
        var killType = unit switch
        {
            Missile => KillType.Missile,
            Building => KillType.Building,
            Aircraft => KillType.Aircraft,
            Ship => KillType.Ship,
            _ => KillType.Vehicle
        };
        
        // START ADDED CODE
        Plugin.OnKillBacking?.Invoke(killerPUnit, killedPUnit, killType, cause, killerWeaponName, isTeamkill);
        // END ADDED CODE
        
        NetworkSceneSingleton<MessageManager>.i?.RpcKillMessage(killerID, unit.persistentID, killType, cause);
    }
    
    private static string GetName(PersistentUnit unit)
    {
        if (unit.player?.CSteamID == null || unit.unitName.LastIndexOf('[') == -1) return unit.unitName;
        var s = unit.unitName;
        return s.Substring(s.LastIndexOf('[') + 1, s.LastIndexOf(']') - (s.LastIndexOf('[') + 1));
    }
}