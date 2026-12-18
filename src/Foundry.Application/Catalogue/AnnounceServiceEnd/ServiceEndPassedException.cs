using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Refusal: the date until which the version was served is already passed: it is not moved any more (FR-305, Q2).</summary>
public sealed class ServiceEndPassedException(ApiVersion version, DateOnly until) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ServiceEndPassed";

    public ApiVersion Version { get; } = version;

    public DateOnly Until { get; } = until;
}
