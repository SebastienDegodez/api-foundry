namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal of a decision on what the partner companies see of an API (its openings, its masks) asked by a member of the team that
/// owns it who does not administer its team space: the right « Partners: Manage » is missing (A2.2).
/// </summary>
public sealed class PartnersManagementMissingException(string teamSpace) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnersManagementMissing";

    public string TeamSpace { get; } = teamSpace;
}
