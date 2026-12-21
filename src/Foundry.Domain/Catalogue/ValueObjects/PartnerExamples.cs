using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The examples of an API a partner company reads (FR-104, FR-607, Q2), first-class collection: the verified ones alone,
/// reviewed by a person and replayed with success in Microcks, in their order; never one the team's rule accepted, never
/// one whose last test failed, never one the traffic observed gave, a partner seeing nothing of the traffic (FR-607,
/// principle 7).
/// </summary>
public sealed record PartnerExamples
{
    private readonly ValueList<PartnerExample> examples;

    private PartnerExamples(ValueList<PartnerExample> examples)
    {
        this.examples = examples;
    }

    /// <summary>These examples, as a view kept them.</summary>
    public static PartnerExamples Of(IEnumerable<PartnerExample> kept) => new(kept.ToValueList());

    /// <summary>The verified examples among those delivered for the API, but those the traffic gave, as a partner reads them.</summary>
    public static PartnerExamples VerifiedIn(ApiExamples delivered) =>
        Of(delivered.All.Where(example => example.Verified() && !example.Observed()).Select(PartnerExample.Of));

    /// <summary>Every example, in their order.</summary>
    public IReadOnlyList<PartnerExample> All => examples;

    /// <summary>The examples of this operation, in their order.</summary>
    public IReadOnlyList<PartnerExample> For(OperationKey operation) => [.. examples.Where(example => example.Example.Operation == operation)];
}
