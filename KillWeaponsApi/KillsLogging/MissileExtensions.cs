using NuclearOption.Networking;
using UnityEngine;

namespace NOKW.API.KillsLogging;

/// <summary>
/// Various extension functions for missile class and it's subclasses
/// </summary>
public static class MissileExtensions
{
    /// <summary>
    /// Extension function for HasShockwaveReached
    /// </summary>
    /// <param name="influencedObject"></param>
    /// <param name="blastOrigin"></param>
    /// <param name="blastPropagation"></param>
    /// <param name="overpressure"></param>
    /// <param name="blastYield"></param>
    /// <param name="blastPower"></param>
    /// <param name="ownerID"></param>
    /// <param name="weaponName"></param>
    /// <returns></returns>
    public static bool HasShockwaveReached(
        this Shockwave.InfluencedObject influencedObject,
        Vector3 blastOrigin,
        float blastPropagation,
        float overpressure,
        float blastYield,
        float blastPower,
        PersistentID ownerID,
        string weaponName)
    {
        if (influencedObject.collider == null)
            return true;
        blastPropagation += influencedObject.averageRadius;
        if (Vector3.SqrMagnitude(influencedObject.collider.bounds.center - blastOrigin) >
            (double)blastPropagation * blastPropagation)
            return false;
        var sphereArea = 3.1415927f * influencedObject.averageRadius * influencedObject.averageRadius;
        var mass = influencedObject.rb != null ? influencedObject.rb.mass : 0.0f;
        var blastDamage =
            Mathf.Clamp(Mathf.Max(blastPower * blastPower, blastPropagation * blastPropagation) / sphereArea, 0.0f,
                10f);
        if (influencedObject.damageable != null)
        {
            var armorProperties = influencedObject.damageable.GetArmorProperties();
            blastDamage /= (float)(1.0 + armorProperties.blastArmor * 0.019999999552965164);
            var unit = influencedObject.damageable.GetUnit();
            mass = influencedObject.damageable.GetMass();
            if (unit is Building building)
                building.RegisterRecentExplosion(blastOrigin.ToGlobalPosition(), blastYield);
            if (NetworkManagerNuclearOption.i.Server.Active)
                influencedObject.damageable.TakeDamage(0.0f, overpressure, Mathf.Clamp01(blastDamage), 0.0f, 0.0f,
                    ownerID, weaponName);
        }
        
        if (influencedObject.rb == null || !(mass > 0.0)) return true;
        var forceMagnitude = Mathf.Min((float)((double)sphereArea * Mathf.Clamp01(blastDamage) * overpressure * 25.0),
            blastYield * 200f, 60f * mass);
        influencedObject.rb.AddForceAtPosition(
            (influencedObject.collider.bounds.center - blastOrigin).normalized * forceMagnitude,
            influencedObject.collider.bounds.center, ForceMode.Impulse);
        return true;
    }
}