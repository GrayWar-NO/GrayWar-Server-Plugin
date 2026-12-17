using System.Runtime.CompilerServices;

namespace NOKW.API.KillsLogging;

/// <summary>
///  State class that will be attached to shockwaves to log their weapon type.
/// </summary>
// ReSharper disable once ClassNeverInstantiated.Global
public class ShockwaveWeaponTypeLog
{
    /// <summary>
    /// Name of the weapon that triggered the shockwave.
    /// </summary>
    public string WeaponName = "";
}

/// <summary>
/// storage class for attaching weapon types to shockwaves
/// </summary>
public static class ShockwaveWeaponTypeStorage
{
    private static readonly ConditionalWeakTable<Shockwave, ShockwaveWeaponTypeLog> Table = new();

    /// <summary>
    /// Get the weapon storage for an unit.
    /// </summary>
    /// <param name="shockwave"></param>
    /// <returns></returns>
    public static ShockwaveWeaponTypeLog Get(Shockwave shockwave)
    {
        return Table.GetOrCreateValue(shockwave);
    }
}