using System.Runtime.CompilerServices;
using UnityEngine;

namespace NOKW.API.KillsLogging;

/// <summary>
///  State class that will be attached to shockwaves to log their weapon type.
/// </summary>
// ReSharper disable once ClassNeverInstantiated.Global
public class UnitPartDamageEffectLog
{
    /// <summary>
    /// Name of the weapon that triggered the shockwave.
    /// </summary>
    public string WeaponName = "";
}

/// <summary>
/// storage class for attaching weapon types to shockwaves
/// </summary>
public static class UnitPartDamageEffectStorage
{
    private static readonly ConditionalWeakTable<GameObject, UnitPartDamageEffectLog> Table = new();
    
    /// <summary>
    /// Get the weapon storage for an unit.
    /// </summary>
    /// <param name="obj"></param>
    /// <returns></returns>
    public static UnitPartDamageEffectLog Get(GameObject obj)
    {
        return Table.GetOrCreateValue(obj);
    }
}