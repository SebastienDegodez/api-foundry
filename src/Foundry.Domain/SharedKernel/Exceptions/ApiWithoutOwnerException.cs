namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Refusal: no team owns the API, so nobody changes it and nothing of it but its name, its protocol, its version and its import date is
/// read (A4.2, FR-501). A command that calls a mock gives the same refusal when Foundry cannot tell the owner.
/// </summary>
public sealed class ApiWithoutOwnerException(ApiName api, OwnerKnowledge knowledge) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiWithoutOwner";

    public ApiName Api { get; } = api;

    /// <summary>Whether it is known that no team owns the API, or Foundry cannot tell its owner.</summary>
    public OwnerKnowledge Knowledge { get; } = knowledge;
}
