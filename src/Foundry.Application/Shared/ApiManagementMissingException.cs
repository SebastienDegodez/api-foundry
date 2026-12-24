namespace Foundry.Application.Shared;

/// <summary>
/// Refusal of a decision that manages an API (who may read it, its recette address, the end of service of a version) asked by a member of the team
/// that owns it who does not administer its team space: the right « API: Manage » is missing (A2.2).
/// </summary>
public sealed class ApiManagementMissingException(string teamSpace) : Exception(Reason)
{
    public const string Reason = "ApiManagementMissing";

    public string TeamSpace { get; } = teamSpace;
}
