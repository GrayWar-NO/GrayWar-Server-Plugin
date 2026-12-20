using System.Collections.Generic;
using HarmonyLib;

namespace NOKW.API.KillsLogging;

/// <summary>
/// Class for logging kills
/// </summary>
[HarmonyPatch(typeof(Unit))]
public class UnitPatch
{
    /// <summary>
    /// 
    /// </summary>
    /// <param name="__instance"></param>
    /// <param name="cause"></param>
    /// <returns></returns>
    [HarmonyPrefix]
    [HarmonyPatch(nameof(Unit.ReportKilled), typeof(KillCause))]
    public static bool ReportKilledPrefix(Unit __instance, KillCause cause)
    {
        WeaponLoggingExtensions.ReportKilled(__instance, cause);
        return false;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="__instance"></param>
    /// <param name="lastDamagedBy"></param>
    /// <param name="damageAmount"></param>
    /// <returns></returns>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(Unit.RecordDamage))]
    public static void RecordDamagePostfix(Unit __instance, PersistentID lastDamagedBy, float damageAmount)
    {
        var weaponName = DamageContext.WeaponName ?? "Unknown modded way of killing";
        
        var state = Plugin.WeaponStorage.Get(__instance);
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
}
