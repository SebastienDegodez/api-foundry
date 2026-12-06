namespace Foundry.Application.Proposal;

/// <summary>
/// The code of the technique that produced a review item, as Test design publishes it in each <c>ReviewItemDraft</c>
/// (<c>nominal</c>, <c>declared-error</c>, <c>constraint-negative</c>, <c>boundary-values</c>,
/// <c>equivalence-partitions</c>, <c>gherkin</c>).
/// </summary>
public sealed record TechniqueCode(string Value)
{
    private const string Nominal = "nominal";

    /// <summary>The techniques of the error responses the contract declares (E1.2, E1.17).</summary>
    private static readonly string[] Errors = ["declared-error", "constraint-negative"];

    public bool IsNominal() => Nominal == Value;

    /// <summary>Whether it designs the example of a declared error response.</summary>
    public bool AnswersError() => Errors.Contains(Value);
}
