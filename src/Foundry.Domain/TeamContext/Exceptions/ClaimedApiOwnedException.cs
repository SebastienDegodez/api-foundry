using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>Refusal: this API belongs to a team space, so nobody claims it (A4.4).</summary>
public sealed class ClaimedApiOwnedException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClaimedApiOwned";

    public ApiName Api { get; } = api;
}
