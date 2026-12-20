using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BepInEx;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace NOKW.API.KillsLogging;

[HarmonyPatch]
internal class SeekerOnJam
{
    [HarmonyTargetMethods]
    [UsedImplicitly]
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(ARHSeeker), nameof(ARHSeeker.ARHSeeker_OnJam));
        yield return AccessTools.Method(typeof(SARHSeeker), nameof(SARHSeeker.SARHSeeker_OnJam));
    }
    
    [HarmonyPrefix]
    [HarmonyPatch]
    internal static void Prefix(object __instance, Unit.JamEventArgs e, out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = "Radar jamming pod";
    }
    
    [HarmonyFinalizer]
    [HarmonyPatch]
    internal static void Finalizer(object __instance, Unit.JamEventArgs e, string? __state)
    {
        DamageContext.WeaponName = __state;
    }
}

[HarmonyPatch(typeof(ARHSeeker), nameof(ARHSeeker.DatalinkMode))]
// ReSharper disable once InconsistentNaming
internal class PatchARHSeekerDatalinkMode
{
    [HarmonyPrefix]
    [HarmonyPatch]
    internal static void Prefix(ARHSeeker __instance, out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = __instance.missile.info.weaponName;
    }
    
    [HarmonyFinalizer]
    [HarmonyPatch]
    internal static void Finalizer(ARHSeeker __instance, string? __state)
    {
        DamageContext.WeaponName = __state;
    }
}

[HarmonyPatch(typeof(IRSeeker), nameof(IRSeeker.IRLockCheck))]
// ReSharper disable once InconsistentNaming
internal class PatchIRSeekerLockCheck
{
    [HarmonyPrefix]
    [HarmonyPatch]
    internal static void Prefix(IRSeeker __instance, out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = __instance.missile.info.weaponName;
    }
    
    [HarmonyFinalizer]
    [HarmonyPatch]
    internal static void Finalizer(IRSeeker __instance, string? __state)
    {
        DamageContext.WeaponName = __state;
    }
}

[HarmonyPatch(typeof(Laser), nameof(Laser.FixedUpdate))]
internal class PatchLaserFixedUpdate
{
    [HarmonyPrefix]
    [HarmonyPatch]
    internal static void Prefix(Laser __instance, out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = __instance.info.weaponName;
    }
    
    [HarmonyFinalizer]
    [HarmonyPatch]
    internal static void Finalizer(Laser __instance, string? __state)
    {
        DamageContext.WeaponName = __state;
    }
}

[HarmonyPatch]
internal class PatchFuelTankFire
{
    [HarmonyTargetMethod]
    [UsedImplicitly]
    private static MethodBase TargetMethod()
    {
        var originalMethod = typeof(FuelTank).GetMethod(nameof(FuelTank.FuelTankFire),
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        
        var asyncAttr = originalMethod!.GetCustomAttribute<AsyncStateMachineAttribute>();
        
        if (asyncAttr == null)
        {
            return originalMethod!;
        }
        
        var stateMachineType = asyncAttr.StateMachineType;
        
        return stateMachineType!.GetMethod("MoveNext",
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    }
    
    [HarmonyPrefix]
    [UsedImplicitly]
    private static void Prefix(out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = "Fuel tank fire";
    }
    
    [HarmonyFinalizer]
    [UsedImplicitly]
    private static Exception? Finalizer(Exception? __exception, string? __state)
    {
        DamageContext.WeaponName = __state;
        return __exception;
    }}

[HarmonyPatch(typeof(AeroPart), nameof(AeroPart.OnCollisionEnter))]
internal class PatchCollisionDamage
{
    [HarmonyPrefix]
    [UsedImplicitly]
    private static void Prefix(out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = "Collision";
    }
    
    [HarmonyFinalizer]
    [UsedImplicitly]
    private static Exception? Finalizer(Exception? __exception, string? __state)
    {
        DamageContext.WeaponName = __state;
        return __exception;
    }    
}

[HarmonyPatch(typeof(DamageParticles), nameof(DamageParticles.SlowUpdate))]
internal class PatchSlowFireUpdate
{
    [HarmonyPrefix]
    [UsedImplicitly]
    private static void Prefix(out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = "Fire";
    }
    
    [HarmonyFinalizer]
    [UsedImplicitly]
    private static Exception? Finalizer(Exception? __exception, string? __state)
    {
        DamageContext.WeaponName = __state;
        return __exception;
    }
}

[HarmonyPatch(typeof(BulletSim.Bullet), nameof(BulletSim.Bullet.TrajectoryTrace))]
internal class PatchBulletTrajectoryTrace
{
    [HarmonyPrefix]
    [UsedImplicitly]
    private static void Prefix(WeaponInfo info, out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = info.weaponName;
    }
    
    [HarmonyFinalizer]
    [UsedImplicitly]
    private static Exception? Finalizer(Exception? __exception, string? __state)
    {
        DamageContext.WeaponName = __state;
        return __exception;
    }
}

[HarmonyPatch(typeof(ImpactDetector), nameof(ImpactDetector.FixedUpdate))]
internal class PatchImpactDetectorFixedUpdate
{
    [HarmonyPrefix]
    [UsedImplicitly]
    private static void Prefix(out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = "Ground impact";
    }
    
    [HarmonyFinalizer]
    [UsedImplicitly]
    private static Exception? Finalizer(Exception? __exception, string? __state)
    {
        DamageContext.WeaponName = __state;
        return __exception;
    }    
}

[HarmonyPatch]
internal class PatchUnitHitOnPhysicsFrame
{
    
    [UsedImplicitly]
    [HarmonyTargetMethod]
    private static MethodBase TargetMethod()
    {
        // Get the async state machine generated for HitOnPhysicsFrame
        var method = AccessTools.Method(typeof(Unit), nameof(Unit.HitOnPhysicsFrame));
        var attr = method.GetCustomAttribute<AsyncStateMachineAttribute>();
        
        return attr == null
            ? throw new Exception("HitOnPhysicsFrame is not an async method")
            :
            // Patch MoveNext instead
            AccessTools.Method(attr.StateMachineType, "MoveNext");
    }
    
    [UsedImplicitly]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var list = new List<CodeInstruction>(instructions);
        var weaponNameField = AccessTools.Field(typeof(WeaponInfo), nameof(WeaponInfo.weaponName));
        IEnumerable<CodeInstruction> loader;
        
        if (Debug.isDebugBuild)
        {
            // Debug builds: WeaponInfo is stored in a state machine field (stfld)
            FieldInfo? weaponInfoField = null;
            
            foreach (var instr in list)
            {
                if (instr.opcode != OpCodes.Stfld || instr.operand is not FieldInfo fi
                                                  || fi.FieldType != typeof(WeaponInfo)) continue;
                weaponInfoField = fi;
                break;
            }
            
            if (weaponInfoField is null)
                throw new NullReferenceException("No weaponInfo field found in provided method (debug build)");
            
            loader =
            [
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldfld, weaponInfoField),
                new CodeInstruction(OpCodes.Ldfld, weaponNameField)
            ];
        }
        else
        {
            // Release builds: WeaponInfo is stored in a local variable (stloc_S)
            LocalBuilder? weaponInfoLocal = null;
            
            foreach (var instr in list)
            {
                if (instr.opcode != OpCodes.Stloc_S || instr.operand is not LocalBuilder lb
                                                    || lb.LocalType != typeof(WeaponInfo)) continue;
                weaponInfoLocal = lb;
                break;
            }
            
            if (weaponInfoLocal is null)
                throw new NullReferenceException("No weaponInfo local found in provided method (release build)");
            
            loader =
            [
                new CodeInstruction(OpCodes.Ldloc_S, weaponInfoLocal),
                new CodeInstruction(OpCodes.Ldfld, weaponNameField)
            ];
        }
        
        return ArmorPenetrateTranspiler.Inject(list, loader);
    }
}

[HarmonyPatch(typeof(Missile), nameof(Missile.PenetrateObject))]
internal class PatchMissilePenetrateObject
{
    [HarmonyPrefix]
    [UsedImplicitly]
    private static void Prefix(Missile __instance, out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = __instance.info.weaponName;
    }
    
    [HarmonyFinalizer]
    [UsedImplicitly]
    private static Exception? Finalizer(Exception? __exception, string? __state)
    {
        DamageContext.WeaponName = __state;
        return __exception;
    }
}

[HarmonyPatch(typeof(Unit), nameof(Unit.RegisterHit))]
internal class PatchUnitRegisterHit
{
    [HarmonyPrefix]
    [UsedImplicitly]
    private static void Prefix(WeaponInfo weaponInfo, out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = weaponInfo.weaponName;
    }
    
    [HarmonyFinalizer]
    [UsedImplicitly]
    private static Exception? Finalizer(Exception? __exception, string? __state)
    {
        DamageContext.WeaponName = __state;
        return __exception;
    }    
}

[HarmonyPatch(typeof(ExplosionTester), nameof(ExplosionTester.Detonate))]
internal class PatchExplosionTester
{
    [HarmonyPrefix]
    [UsedImplicitly]
    private static void Prefix(out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = "Explosion tester";
    }
    
    [HarmonyFinalizer]
    [UsedImplicitly]
    private static Exception? Finalizer(Exception? __exception, string? __state)
    {
        DamageContext.WeaponName = __state;
        return __exception;
    }
}

[HarmonyPatch]
internal class PatchMissileExplosionForceOnPhysicsFrame
{
    [HarmonyTargetMethod]
    [UsedImplicitly]
    private static MethodBase TargetMethod()
    {
        // Get the async state machine generated for HitOnPhysicsFrame
        var method = AccessTools.Method(typeof(Missile), nameof(Missile.ExplosionForceOnPhysicsFrame));
        var attr = method.GetCustomAttribute<AsyncStateMachineAttribute>();
        
        var tm = attr == null
            ? throw new Exception("ExplosionForceOnPhysicsFrame is not an async method")
            :
            // Patch MoveNext instead
            AccessTools.Method(attr.StateMachineType, "MoveNext");
        
        Plugin.Logger.LogDebug($"found method {method} for Missile.ExplosionForceOnPhysicsFrame.");
        
        return tm;
    }
    
    [HarmonyTranspiler]
    [UsedImplicitly]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var missileWeaponInfo = AccessTools.Field(typeof(Missile), nameof(Missile.info));
        var weaponNameField = AccessTools.Field(typeof(WeaponInfo), nameof(WeaponInfo.weaponName));
        
        
        if (Debug.isDebugBuild)
        {
            var matcher = new CodeMatcher(instructions)
                .MatchForward(false,
                    new CodeMatch(OpCodes.Ldarg_0),
                    new CodeMatch(OpCodes.Ldfld),
                    new CodeMatch(OpCodes.Ldfld),
                    new CodeMatch(OpCodes.Call,
                        AccessTools.Method(typeof(DamageEffects), nameof(DamageEffects.BlastFrag)))
                    );
            if (matcher.IsValid)
            {
                var loadStateMachineInstance = matcher.Instruction;
                matcher.Advance(1);
                var loadMissile = matcher.Instruction;
                matcher.Advance(2);
                matcher.InsertAndAdvance(loadStateMachineInstance, loadMissile,
                    new CodeInstruction(OpCodes.Ldfld, missileWeaponInfo),
                    new CodeInstruction(OpCodes.Ldfld, weaponNameField)
                );
            }
            
            return BlastFragTranspiler.Inject(matcher.InstructionEnumeration(), []);
        }
        
        var loader = new[]
        {
            new CodeInstruction(OpCodes.Ldloc_1),
            new CodeInstruction(OpCodes.Ldfld, missileWeaponInfo),
            new CodeInstruction(OpCodes.Ldfld, weaponNameField)
        };
        return BlastFragTranspiler.Inject(instructions, loader);
    }
}

[HarmonyPatch(typeof(Explosion), nameof(Explosion.SimulateForce))]
internal class PatchExplosionSimForce
{
    [HarmonyPrefix]
    [UsedImplicitly]
    private static void Prefix(out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = "Unknown Codepath Explosion.SimulateForce";
    }
    
    [HarmonyFinalizer]
    [UsedImplicitly]
    private static Exception? Finalizer(Exception? __exception, string? __state)
    {
        DamageContext.WeaponName = __state;
        return __exception;
    }
}

[HarmonyPatch(typeof(Shockwave), nameof(Shockwave.Update))]
internal class PatchShockwaveUpdate
{
    [HarmonyPrefix]
    [UsedImplicitly]
    private static void Prefix(Shockwave __instance, out string? __state)
    {
        __state = DamageContext.WeaponName;
        DamageContext.WeaponName = ShockwaveWeaponTypeStorage.Get(__instance).WeaponName;
    }
    
    [HarmonyFinalizer]
    [UsedImplicitly]
    private static Exception? Finalizer(Exception? __exception, string? __state)
    {
        DamageContext.WeaponName = __state;
        return __exception;
    }
}

[HarmonyPatch(typeof(Shockwave), nameof(Shockwave.Start))]
internal class PatchShockwaveCreate
{
    [HarmonyPatch]
    [HarmonyPostfix]
    private static void Postfix(Shockwave __instance)
    {
        var name = UnitPartDamageEffectStorage.Get(__instance.gameObject).WeaponName;
        if (name.IsNullOrWhiteSpace()) return;
        var swLog = ShockwaveWeaponTypeStorage.Get(__instance);
        swLog.WeaponName = name;
    }
}