using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: the version of the contract a lock fixes is no longer served by the catalogue (FR-405, EP-004-S04 Q1); the
/// command writes nothing and proposes <c>--update</c>.
/// </summary>
public sealed class LockedVersionNotServedException(ApiIdentity api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "LockedVersionNotServed";

    public ApiIdentity Api { get; } = api;
}
