namespace Foundry.Domain.TeamContext;

/// <summary>
/// What a team's <c>config.yaml</c> says about its confidence threshold (E4.3, E5.3): the threshold, and whether it is valid.
/// A configuration that names none has the default 0.80, valid; one that writes something else, or cannot be read, has the
/// default 0.80 marked not valid, so that nothing is decided automatically on it.
/// </summary>
public sealed record ConfidenceThresholdReading(ConfidenceThreshold Threshold, bool Valid)
{
    /// <summary>The reading of a configuration that cannot be read, or names a value that is not a valid threshold: the default threshold, not valid.</summary>
    public static ConfidenceThresholdReading NotValid() => new(ConfidenceThreshold.Unset(), false);
}
