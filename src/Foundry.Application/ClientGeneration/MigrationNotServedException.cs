using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>Refusal: the catalogue does not serve the version aimed at (FR-505): never in force, or its contract is not in Microcks yet.</summary>
public sealed class MigrationNotServedException(ApiIdentity api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "MigrationNotServed";

    public ApiIdentity Api { get; } = api;
}
