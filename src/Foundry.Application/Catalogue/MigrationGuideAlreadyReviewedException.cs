using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Refusal: the guide was already accepted or rejected, and a review is final (FR-304).</summary>
public sealed class MigrationGuideAlreadyReviewedException(ApiName api, string guide) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "MigrationGuideAlreadyReviewed";

    public ApiName Api { get; } = api;

    public string Guide { get; } = guide;
}
