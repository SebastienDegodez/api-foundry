using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Refusal: no exchange of the team space matches an operation of this API, or the team space has no such API; there is
/// no candidate to propose (E2.3).
/// </summary>
public sealed class TrafficCandidatesNotFoundException(ApiIdentity api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TrafficCandidatesNotFound";

    public ApiIdentity Api { get; } = api;
}
