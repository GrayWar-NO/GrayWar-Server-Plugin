using System;
using HarmonyLib;

namespace NOKW.API.KillsLogging;

internal static class DetonationContext
{
    internal static string? WeaponName;
}

[HarmonyPatch(typeof(Missile), nameof(Missile.UserCode_RpcDetonate_897349600))]
internal class PatchMissileRPCDetonate
{
    [HarmonyPrefix]
    [HarmonyPatch]
    static void Prefix(Missile __instance, out string? __state)
    {
        __state = DetonationContext.WeaponName;
        DetonationContext.WeaponName = __instance.info?.weaponName;
    }
    
    [HarmonyFinalizer]
    [HarmonyPatch]
    static Exception? Finalizer(Exception? __exception, string? __state)
    {
        DetonationContext.WeaponName = __state;
        return __exception;
    }
}

[HarmonyPatch(typeof(Shockwave))]
internal class PatchShockwaveSetOwner
{
    [HarmonyPrefix]
    [HarmonyPatch(nameof(Shockwave.SetOwner))]
    static void Prefix(Shockwave __instance)
    {
        var name = DetonationContext.WeaponName;
        if (name == null || string.IsNullOrWhiteSpace(name)) return;
        ShockwaveWeaponTypeStorage.Get(__instance).WeaponName = name;
    }
}