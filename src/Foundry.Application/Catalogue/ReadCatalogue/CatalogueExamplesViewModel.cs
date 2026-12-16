using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The examples of an API of the catalogue, as any internal team reads them (FR-102, FR-104): how many a person reviewed and
/// a merged pull request delivered, and when the last of them merged; none before the first one. Never the examples the
/// team's rule accepted. Besides, how many of them are verified, reviewed and replayed with success by their last test in
/// Microcks, dated by the most recent of those tests (EP-001-S13); none before the first one.
/// </summary>
public sealed record CatalogueExamplesViewModel(int Reviewed, DateTimeOffset? DeliveredAt)
{
    /// <summary>How many of its reviewed examples are verified: their last test in Microcks passed (EP-001-S13).</summary>
    public int Verified { get; init; }

    /// <summary>When the most recent last test of its verified examples was launched; none when none is verified.</summary>
    public DateTimeOffset? VerifiedAt { get; init; }

    /// <summary>No example reviewed and delivered.</summary>
    public static CatalogueExamplesViewModel None { get; } = new(0, null);

    /// <summary>The count and the date of these examples.</summary>
    public static CatalogueExamplesViewModel Of(ApiExamples examples) => new(examples.ReviewedCount(), examples.LastReviewedDeliveryAt())
    {
        Verified = examples.VerifiedCount(),
        VerifiedAt = examples.LastVerifiedAt(),
    };
}
