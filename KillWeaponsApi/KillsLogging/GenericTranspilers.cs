using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace NOKW.API.KillsLogging;

internal static class ArmorPenetrateTranspiler
{
    private static readonly Type[] OriginalParameters =
    [
        typeof(Vector3),
        typeof(Vector3),
        typeof(float),
        typeof(float),
        typeof(float),
        typeof(PersistentID)
    ];

    private static readonly Type[] NewParameters =
    [
        typeof(Vector3),
        typeof(Vector3),
        typeof(float),
        typeof(float),
        typeof(float),
        typeof(PersistentID),
        typeof(string)
    ];

    private static readonly MethodInfo Original =
        AccessTools.Method(typeof(DamageEffects), nameof(DamageEffects.ArmorPenetrate), OriginalParameters);

    private static readonly MethodInfo Replacement =
        AccessTools.Method(typeof(ArmorPenetrateTranspiler), nameof(ArmorPenetrateWithWeaponName),
            NewParameters);

    internal static IEnumerable<CodeInstruction> Inject(
        IEnumerable<CodeInstruction> instructions,
        IEnumerable<CodeInstruction> loadWeaponName)
    {
        var found = false;
        var loader = loadWeaponName.ToList();
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(Original))
            {
                found = true;
                // stack before:
                // Unit, PersistentID, float

                foreach (var emit in loader)
                    yield return emit.Clone();

                // stack after:
                // Unit, PersistentID, float, string

                yield return new CodeInstruction(OpCodes.Call, Replacement);
            }
            else
            {
                yield return instruction;
            }
        }
        if (!found) Plugin.Logger.LogError($"FAILED TO FIND TRANSPILE TARGET FOR {Original}");
    }
    
    private static void ArmorPenetrateWithWeaponName(
        Vector3 position,
        Vector3 velocity,
        float muzzleVelocity,
        float pierceDamage,
        float blastDamage,
        PersistentID dealerID,
        string weaponName)
    {
        var state = DamageContext.WeaponName;
        DamageContext.WeaponName = weaponName;
        try
        {
            DamageEffects.ArmorPenetrate(position, velocity, muzzleVelocity, pierceDamage, blastDamage, dealerID);
        }
        finally
        {
            DamageContext.WeaponName = state;
        }
    }
}

internal static class BlastFragTranspiler
{
    private static readonly MethodInfo Original =
        AccessTools.Method(typeof(DamageEffects), nameof(DamageEffects.BlastFrag));

    private static readonly MethodInfo Replacement =
        AccessTools.Method(typeof(BlastFragTranspiler), nameof(BlastFragTranspiler.BlastFragWithWeaponName));

    /// <summary>
    /// 
    /// </summary>
    /// <param name="instructions"></param>
    /// <param name="loadWeaponName"></param>
    /// <returns></returns>
    public static IEnumerable<CodeInstruction> Inject(
        IEnumerable<CodeInstruction> instructions,
        IEnumerable<CodeInstruction> loadWeaponName)
    {
        var found = false;
        var loader = loadWeaponName.ToList();
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(Original))
            {
                found = true;
                // stack before:
                // Unit, PersistentID, float

                foreach (var emit in loader)
                {
                    yield return emit.Clone();
                }
                // stack after:
                // Unit, PersistentID, float, string

                yield return new CodeInstruction(OpCodes.Call, Replacement);
            }
            else
            {
                yield return instruction;
            }
        }
        if (!found) Plugin.Logger.LogError($"FAILED TO FIND TRANSPILE TARGET FOR {Original}");
    }
    
    private static void BlastFragWithWeaponName(
        float blastYield,
        Vector3 blastPosition,
        PersistentID dealerID,
        PersistentID missileID,
        string weaponName)
    {
        var state = DamageContext.WeaponName;
        DamageContext.WeaponName = weaponName;
        try
        {
            DamageEffects.BlastFrag(blastYield, blastPosition, dealerID, missileID);
        }
        finally
        {
            DamageContext.WeaponName = state;
        }
    }
}
