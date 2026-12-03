using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace NOKW.API.KillsLogging;

/// <summary>
///     Patches ApplyDamage's damageEffect instantiations.
/// </summary>
[HarmonyPatch(typeof(UnitPart), nameof(UnitPart.ApplyDamage))]
public class UnitPartPatch
{
    private static readonly MethodInfo Instantiate = typeof(Object)
        .GetMethods()
        .Single(method =>
            method.Name == nameof(Object.Instantiate) &&
            method.IsGenericMethodDefinition &&
            method.GetGenericArguments().Length == 1 &&
            method.GetParameters().Length == 2 &&
            method.GetParameters()[0].ParameterType.IsGenericParameter &&
            method.GetParameters()[1].ParameterType == typeof(Transform))
        .MakeGenericMethod(typeof(GameObject));
    
    private static GameObject Behaviour(GameObject go, UnitPart part)
    {
        var log = UnitPartDamageEffectStorage.Get(go);
        log.WeaponName = $"{part.parentUnit.unitName} explosion";
        return go;
    }
    
    [HarmonyPatch]
    [HarmonyTranspiler]
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var matcher = new CodeMatcher(instructions)
            .MatchForward(true,
                new CodeMatch(OpCodes.Call, Instantiate)
            ).Repeat(m => m
                .Advance(1)
                .Insert(
                    new CodeInstruction(OpCodes.Ldarg_0),
                    new CodeInstruction(
                    OpCodes.Call,
                AccessTools.Method(typeof(UnitPartPatch), nameof(Behaviour))
                    )),
                _ => Plugin.Logger.LogWarning("Failed to patch UnitPart.ApplyDamage")
            );
        
        return matcher.InstructionEnumeration();
    }
}