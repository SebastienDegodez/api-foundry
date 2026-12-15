namespace Foundry.Domain.Design;

/// <summary>A declared body: its optional schema and its declared examples.</summary>
public sealed record BodySpecification(SchemaSpecification? Schema, DeclaredExamples Examples)
{
    /// <summary>
    /// Whether it leaves an error to Problem Details: it declares no example, and no schema or one that leaves it
    /// (<see cref="SchemaSpecification.LeavesToProblemDetails"/>), the media type being <c>application/problem+json</c>
    /// when <paramref name="problemMedia"/>.
    /// </summary>
    internal bool LeavesToProblemDetails(ExampleValue problem, bool problemMedia) =>
        Examples.First() is null && (Schema?.LeavesToProblemDetails(problem, problemMedia) ?? true);

    /// <summary>
    /// The value its schema resolves to in a response of <paramref name="status"/>, the first declared example enclosing
    /// it; that example alone without schema.
    /// </summary>
    internal ExampleValue? NominalValue(ExampleValues values, string status) => values.ResponseBody(Schema, Examples.First(), status);
}
