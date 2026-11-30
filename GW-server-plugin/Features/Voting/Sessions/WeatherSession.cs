using System;
using System.Linq;
using BepInEx.Configuration;
using NuclearOption.Networking;

namespace GW_server_plugin.Features.Voting.Sessions;

/// <summary>
///     VoteSession for weather
/// </summary>
[AutoVoteSession("Weather Intensity", "weather")]
public class WeatherSession : ConfigurableVoteSession<WeatherSession, EquatableWeatherSet>
{
    /// <inheritdoc />
    public WeatherSession(Player initiator, string? response) : base(initiator, response)
    {
        var acceptableValuesArray =
            LevelInfo.i.volumetricCloudSettings.weatherSets.Select(s => new EquatableWeatherSet(s)).ToArray();
        AcceptableValues = new AcceptableValueList<EquatableWeatherSet>(acceptableValuesArray);
    }
    
    /// <inheritdoc />
    protected override AcceptableValueBase AcceptableValues { get; }
    
    /// <inheritdoc />
    protected override EquatableWeatherSet? DefaultVote => null;
    
    /// <inheritdoc />
    protected override string ValueStringGetter(EquatableWeatherSet value) => value.Set.displayName.ToLowerInvariant();
    
    /// <inheritdoc />
    protected override void OnPass(EquatableWeatherSet outcome)
    {
        var cloudSettings = LevelInfo.i.volumetricCloudSettings;
        if (cloudSettings?.weatherSets == null || cloudSettings.weatherSets.Length == 0)
            return;
        
        // Find the index of the chosen weather set
        var index = Array.IndexOf(cloudSettings.weatherSets, outcome.Set);
        if (index == -1)
            index = 0;
        
        var length = cloudSettings.weatherSets.Length;
        
        // Calculate a conditions value that maps to this specific index.
        // Using (index + 0.5f) targets the middle of the valid range for this index.
        var targetConditions = (index + 0.5f) / length;
        
        // Apply it to the network conditions property
        LevelInfo.i.Networkconditions = targetConditions;
    }
    
    /// <inheritdoc />
    protected override void OnFail()
    {
    }
    
    /// <inheritdoc />
    protected override bool TryParseValue(string input, out EquatableWeatherSet? result)
    {
        result = null;
        if (AcceptableValues is not AcceptableValueList<EquatableWeatherSet> avl) return false;
        var validValues = avl.AcceptableValues.Where(v => input == ValueStringGetter(v)).ToList();
        if (!validValues.Any()) return false;
        result = validValues.First();
        return true;
    }
}

/// <summary>
///     IEquatable wrapper for WeatherSet
/// </summary>
public readonly struct EquatableWeatherSet(WeatherSet weatherSet) : IEquatable<EquatableWeatherSet>
{
    /// <summary>
    ///     Wrapped WeatherSet
    /// </summary>
    public WeatherSet Set { get; } = weatherSet;
    
    /// <inheritdoc />
    public bool Equals(EquatableWeatherSet other)
    {
        return Set.Equals(other.Set);
    }
}