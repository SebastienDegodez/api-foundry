using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: no guide of that identifier is proposed now for a breaking change of the API, or the caller belongs to no team
/// that owns it (FR-304): another team's review is indistinguishable from none.
/// </summary>
public sealed class MigrationGuideNotFoundException(ApiName api, string guide) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "MigrationGuideNotFound";

    public ApiName Api { get; } = api;

    public string Guide { get; } = guide;
}
