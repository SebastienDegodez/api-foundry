namespace Foundry.Application.Shared;

/// <summary>
/// Refusal of a change of the traffic of a team space (a recording imported, a divergence decided, a path pattern confirmed or
/// corrected) asked by a member who only reads it: the right « Traffic: Modify » is missing (A2.2).
/// </summary>
public sealed class TrafficChangeMissingException(string teamSpace) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TrafficChangeMissing";

    public string TeamSpace { get; } = teamSpace;
}
