using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The examples a merged pull request delivered for an API in its version in force, as the pass of the catalogue kept them
/// (FR-102, FR-104), first-class collection: those a person reviewed, which the card counts and dates by the merge of the
/// last of them, and those the team's rule accepted, which the page of an operation shows apart and nothing counts. Never an
/// example whose pull request did not merge, never « verified »: none was replayed against the mock yet.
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

    /// <summary>Every example, reviewed or not, in their order.</summary>
    public IReadOnlyList<DeliveredApiExample> All => examples;

    /// <summary>How many examples a person reviewed.</summary>
    public int ReviewedCount() => Reviewed().Count();

    /// <summary>When the pull request of the last example a person reviewed merged; none when no person reviewed one.</summary>
    public DateTimeOffset? LastReviewedDeliveryAt() => Reviewed().Select(example => (DateTimeOffset?)example.DeliveredAt()).Max();

    /// <summary>The examples of this operation a person reviewed, in their order.</summary>
    public IReadOnlyList<DeliveredApiExample> ReviewedOf(OperationKey operation) => [.. Reviewed().Where(example => example.Of(operation))];

    /// <summary>The examples of this operation the team's rule accepted, never reviewed, in their order.</summary>
    public IReadOnlyList<DeliveredApiExample> AutomaticOf(OperationKey operation) =>
        [.. examples.Where(example => !example.ByAPerson() && example.Of(operation))];

    /// <summary>Whether a person reviewed this example of an operation (EP-001-S08): not when the team's rule accepted it, nor when it was not delivered.</summary>
    public bool IsReviewed(ExampleOfOperation example) => Reviewed().Any(reviewed => reviewed.Example == example);

    private IEnumerable<DeliveredApiExample> Reviewed() => examples.Where(example => example.ByAPerson());
}
