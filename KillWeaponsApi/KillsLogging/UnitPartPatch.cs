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
    private static GameObject Behaviour(GameObject go)
    {
        var log = UnitPartDamageEffectStorage.Get(go);
        log.WeaponName = $"{go.name}'s triggered shockwave";
        return go;
    }
    
    [HarmonyPatch]
    [HarmonyTranspiler]
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var matcher = new CodeMatcher(instructions)
            .MatchForward(true,
                new CodeMatch(OpCodes.Call, Instantiate)
            );
        
        if (matcher.IsValid)
        {
            matcher.Insert(new CodeInstruction(OpCodes.Call,
                AccessTools.Method(typeof(UnitPartPatch), nameof(Behaviour))));
        }
        
        return matcher.InstructionEnumeration();
    }
}