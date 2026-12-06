namespace Foundry.Domain.TeamContext;

/// <summary>
/// The bound a retention breaks (§11 Données, H3): under the minimum of 1 day, over the maximum of 30 days, or the whole
/// range for what is not a whole number of days.
/// </summary>
public enum RetentionBound
{
    Minimum,
    Maximum,
    Range,
}
