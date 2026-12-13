using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The examples of an API of the catalogue, as any internal team reads them (FR-102, FR-104): how many a person reviewed and
/// a merged pull request delivered, and when the last of them merged; none before the first one. Never the examples the
/// team's rule accepted, never « verified ».
/// </summary>
public sealed record CatalogueExamplesViewModel(int Reviewed, DateTimeOffset? DeliveredAt)
{
    /// <summary>No example reviewed and delivered.</summary>
    public static CatalogueExamplesViewModel None { get; } = new(0, null);

    /// <summary>The count and the date of these examples.</summary>
    public static CatalogueExamplesViewModel Of(ApiExamples examples) => new(examples.ReviewedCount(), examples.LastReviewedDeliveryAt());
}
