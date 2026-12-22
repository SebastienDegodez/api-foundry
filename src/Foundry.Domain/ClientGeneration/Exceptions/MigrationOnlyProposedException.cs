using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>Refusal: the version aimed at is only proposed by a pull request (FR-505): it may still change, and is a target once merged.</summary>
public sealed class MigrationOnlyProposedException(ApiIdentity api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "MigrationOnlyProposed";

    public ApiIdentity Api { get; } = api;
}
