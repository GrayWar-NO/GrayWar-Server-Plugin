using System;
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
    /// Records damage on an unit.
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
    public static void ReportKilled(this Unit unit)
    {
        if (!UnitRegistry.TryGetPersistentUnit(unit.persistentID, out var killedUnit))
            return;
        // ReSharper disable once InconsistentNaming
        var killedHQ = killedUnit.GetHQ();
        var killerDamage = 0.0f;
        var totalReceivedDamage = 0.0f;
        var state = Plugin.WeaponStorage.Get(unit);
        var weaponCredit = state.WeaponCredit;
        var killerID = PersistentID.None;
        if (unit.damageCredit != null)

        {
            totalReceivedDamage += unit.damageCredit.Sum(keyValuePair => keyValuePair.Value);

            var damageDealerPlayers = new Dictionary<Player, float>();
            foreach (var receivedDamage in unit.damageCredit)
            {
                if (!UnitRegistry.TryGetPersistentUnit(receivedDamage.Key, out var damageDealerUnit)) continue;
                var dealtDamageProportion = receivedDamage.Value / totalReceivedDamage;
                if (dealtDamageProportion < 0.009999999776482582)
                    continue; // process only if dealt damage is significant (over 1%)
                if (receivedDamage.Value >= (double)killerDamage)
                {
                    // Update max damage dealer (killer)
                    killerDamage = receivedDamage.Value;
                    killerID = receivedDamage.Key;
                }

                // ReSharper disable once InconsistentNaming
                var damageDealerHQ = damageDealerUnit.GetHQ();
                if (killedHQ == damageDealerHQ || killedHQ == null) continue;
                var score = Mathf.Sqrt(killedUnit.definition.value) * dealtDamageProportion;
                var reward = score * damageDealerHQ.killReward;
                damageDealerHQ.AddScore(score);
                damageDealerHQ.AddFunds(reward * damageDealerHQ.playerTaxRate);
                if (damageDealerUnit.player == null) continue;
                // add player to dict of damage dealer players
                if (!damageDealerPlayers.ContainsKey(damageDealerUnit.player))
                    damageDealerPlayers.Add(damageDealerUnit.player, 0.0f);
                damageDealerPlayers[damageDealerUnit.player] += dealtDamageProportion;
            }

            foreach (var damageDealer in damageDealerPlayers)
                damageDealer.Key.HQ.ReportKillAction(damageDealer.Key, unit, damageDealer.Value);
        }

        var killedAircraft = unit as Aircraft;
        var killedSteamID = killedAircraft != null ? killedAircraft.Player?.SteamID : killedUnit.player?.SteamID;

        ulong? killerSteamID;
        Aircraft? killerAircraft;

        var killerIsUnit = UnitRegistry.TryGetUnit(killerID, out var killerUnit);
        UnitRegistry.TryGetPersistentUnit(killerID, out var killerPUnit);
        if (killerUnit is Aircraft killerAircraftUnit)
        {
            killerAircraft = killerAircraftUnit;
            killerSteamID = killerAircraft.Player?.SteamID;
        }
        else
        {
            killerAircraft = null;
            killerSteamID = killerPUnit?.player?.SteamID;
        }

        KeyValuePair<string, float>? killerWeapon;
        string killerWeaponName;
        if (!weaponCredit.TryGetValue(killerID, out var killerAircraftWeapons))
        {
            killerWeaponName = "";
        }
        else if (killerAircraftWeapons is null)
        {
            Plugin.Logger.LogError(
                "This should not happen. Something killed something else without recording any dealt damage");
            killerWeaponName = "";
        }
        else
        {
            killerWeapon = killerAircraftWeapons.FirstOrDefault();
            foreach (var kvp in killerAircraftWeapons.Where(kvp => kvp.Value > killerWeapon.Value.Value))
            {
                killerWeapon = kvp;
            }

            killerWeaponName = killerWeapon?.Key ?? "";
        }

        string killedName;
        if (killedSteamID != null && killedUnit.unitName.LastIndexOf('[') != -1)
        {
            var s = killedUnit.unitName;
            killedName = s.Substring(s.LastIndexOf('[') + 1, s.LastIndexOf(']') - (s.LastIndexOf('[') + 1));
        }
        else killedName = killedUnit.unitName;

        string? killerName;
        if (killerSteamID != null && killerPUnit?.unitName.LastIndexOf('[') != -1)
        {
            var s = killerPUnit?.unitName;
            killerName = s?.Substring(s.LastIndexOf('[') + 1, s.LastIndexOf(']') - (s.LastIndexOf('[') + 1));
        }
        else killerName = killerPUnit?.unitName;

        Plugin.Logger.LogDebug($"An {killedName} was killed by {killerName} with weapon {killerWeaponName}");

        bool isTeamKill;

        if (killerAircraft?.Player != null &&
            killerAircraft.NetworkHQ == unit.NetworkHQ &&
            totalReceivedDamage > 1.0)
        {
            isTeamKill = true;
            if (killedAircraft?.Player != null)
            {
                // if player-player TEAMKILL
                var amount = killedAircraft.definition.value + killedAircraft.weaponManager.GetCurrentValue(true);
                killerAircraft.Player.AddScore(-Mathf.Sqrt(killedAircraft.definition.value));
                killerAircraft.Player.AddAllocation(-amount);
                killedAircraft.Player.AddAllocation(amount);
                Plugin.OnPlayerTeamkillBacking?.Invoke(killerAircraft, killedAircraft, killerWeaponName);
            }
            else
                // if player-anything teamkill
                Plugin.OnTeamkillBacking?.Invoke(killerAircraft, killedUnit, killerWeaponName);
        }
        else isTeamKill = false;
        
        
        // ReSharper disable once RedundantCast
        var killedType = unit switch
        {
            Missile _ => KillType.Missile,
            Building _ => KillType.Building,
            Aircraft _ => KillType.Aircraft,
            Ship _ => KillType.Ship,
            _ => KillType.Vehicle
        };
        Plugin.OnKillBacking?.Invoke(killerPUnit, killedUnit, killedType, killerWeaponName, isTeamKill);
        
        if (killerWeaponName.IsNullOrWhiteSpace() && killerPUnit != null)
            Plugin.Logger.LogWarning("Killer weapon name is null or whitespace");
        
        if (NetworkSceneSingleton<MessageManager>.i == null)
            return;
        NetworkSceneSingleton<MessageManager>.i.RpcKillMessage(killerID, unit.persistentID, killedType);
    }
}