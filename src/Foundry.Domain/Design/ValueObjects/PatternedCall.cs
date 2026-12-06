namespace Foundry.Domain.Design;

/// <summary>A call of a flow and the pattern its path takes once decided (E2.12).</summary>
public sealed record PatternedCall(DecidedPattern Pattern, ObservedCall Call)
{
    internal TrafficOperation Operation() => new(Call.Target().Method, Pattern.Pattern);

    /// <summary>Whether a person confirmed or corrected its pattern.</summary>
    internal bool Decided() => Pattern.Status != PatternStatus.Proposed;
}
