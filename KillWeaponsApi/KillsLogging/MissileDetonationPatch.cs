using System;
using HarmonyLib;

namespace NOKW.API.KillsLogging;

[HarmonyPatch(typeof(Missile), nameof(Missile.UserCode_RpcDetonate_897349600))]
internal class MissileRPCDetonatePatch
{
    [HarmonyPrefix]
    [HarmonyPatch]
    static void Prefix(Missile __instance, out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = __instance.info?.weaponName;
    }
    
    [HarmonyFinalizer]
    [HarmonyPatch]
    static Exception? Finalizer(Exception? __exception, string? __state)
    {
        DamageContext.WeaponName = __state;
        return __exception;
    }
}

[HarmonyPatch(typeof(Shockwave))]
internal class ShockwaveSetOwnerPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(nameof(Shockwave.SetOwner))]
    static void Prefix(Shockwave __instance)
    {
        var name = DamageContext.WeaponName;
        if (name == null || string.IsNullOrWhiteSpace(name)) return;
        ShockwaveWeaponTypeStorage.Get(__instance).WeaponName = name;
    }
}