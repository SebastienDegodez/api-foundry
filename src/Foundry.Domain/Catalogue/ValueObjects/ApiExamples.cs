using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The examples a merged pull request delivered for an API in its version in force, as the pass of the catalogue kept them
/// (FR-102, FR-104), first-class collection: those a person reviewed, which the card counts and dates by the merge of the
/// last of them, and those the team's rule accepted, which the page of an operation shows apart and nothing counts. Never an
/// example whose pull request did not merge. Among those a person reviewed, the verified ones, whose last test in Microcks
/// passed (EP-001-S13), which the card counts and dates by the most recent of those tests.
/// </summary>
public sealed record ApiExamples
{
    private readonly ValueList<DeliveredApiExample> examples;

    private ApiExamples(ValueList<DeliveredApiExample> examples)
    {
        this.examples = examples;
    }

    /// <summary>No example delivered.</summary>
    public static ApiExamples None { get; } = new([]);

    /// <summary>These examples delivered, in their order.</summary>
    public static ApiExamples Of(IEnumerable<DeliveredApiExample> delivered) => new(delivered.ToValueList());

    /// <summary>
    /// Whether every delivery could be read. When not, these examples are all that is known: one may be missing, and one a person
    /// reviewed may have been delivered again since without a review.
    /// </summary>
    public bool ReadWhole { get; init; } = true;

    /// <summary>Every example, reviewed or not, in their order.</summary>
    public IReadOnlyList<DeliveredApiExample> All => examples;

    /// <summary>How many examples a person reviewed.</summary>
    public int ReviewedCount() => Reviewed().Count();

    /// <summary>When the pull request of the last example a person reviewed merged; none when no person reviewed one.</summary>
    public DateTimeOffset? LastReviewedDeliveryAt() => Reviewed().Select(example => (DateTimeOffset?)example.DeliveredAt()).Max();

    /// <summary>How many examples are verified: reviewed by a person, their last test in Microcks passed (EP-001-S13).</summary>
    public int VerifiedCount() => Verified().Count();

    /// <summary>When the most recent last test of the verified examples was launched; none when none is verified.</summary>
    public DateTimeOffset? LastVerifiedAt() => Verified().Select(example => example.ReplayedAt()).Max();

    /// <summary>Whether this operation has examples a person reviewed and every one of them is verified (EP-001-S13).</summary>
    public bool AllVerifiedOf(OperationKey operation)
    {
        var reviewed = ReviewedOf(operation);
        return reviewed.Count > 0 && reviewed.All(example => example.Verified());
    }

    /// <summary>The examples of this operation a person reviewed, in their order.</summary>
    public IReadOnlyList<DeliveredApiExample> ReviewedOf(OperationKey operation) => [.. Reviewed().Where(example => example.Of(operation))];

    /// <summary>The examples of this operation the team's rule accepted, never reviewed, in their order.</summary>
    public IReadOnlyList<DeliveredApiExample> AutomaticOf(OperationKey operation) =>
        [.. examples.Where(example => !example.ByAPerson() && example.Of(operation))];

    /// <summary>Whether a person reviewed this example: never one the team's rule accepted.</summary>
    public bool HasReviewed(ExampleOfOperation example) => Reviewed().Any(reviewed => reviewed.Example == example);

    /// <summary>
    /// Whether an agent may read the values of this example (NFR-02): those of an example delivered, by the origins of its last merged
    /// delivery, the only one the pass keeps, and never those of one the team's rule accepted, whatever its API; <paramref name="otherwise"/> for one Foundry never delivered, whose origins it does not know. None
    /// unless every delivery was read (<see cref="ReadWhole"/>): the one that was not may be the last of this example.
    /// </summary>
    public bool AreReadableByAgents(ExampleOfOperation example, bool otherwise)
    {
        var delivered = examples.Where(one => one.Example == example).ToList();
        return ReadWhole && (delivered.Count == 0 ? otherwise : delivered.TrueForAll(one => one.ByAPerson() && one.Trace.Making.IsReadableByAgents()));
    }

    /// <summary>
    /// The examples of this operation a person reviewed whose request is among <paramref name="requested"/>, in their order:
    /// those that pre-fill the trial of the operation on the mock of its API (FR-104, FR-105); never one the team's rule
    /// accepted, never one without a request.
    /// </summary>
    public IReadOnlyList<DeliveredApiExample> TryableOf(OperationKey operation, IEnumerable<ExampleOfOperation> requested)
    {
        var kept = requested.ToHashSet();
        return [.. ReviewedOf(operation).Where(example => kept.Contains(example.Example))];
    }

    /// <summary>The verified examples, by operation and name, in their order: those a replay writes again (FR-302).</summary>
    public IReadOnlyList<ExampleOfOperation> VerifiedExamples() => [.. Verified().Select(example => example.Example)];

    private IEnumerable<DeliveredApiExample> Reviewed() => examples.Where(example => example.ByAPerson());

    private IEnumerable<DeliveredApiExample> Verified() => examples.Where(example => example.Verified());
}
