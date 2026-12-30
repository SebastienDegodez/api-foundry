namespace Foundry.Domain.SharedKernel;

/// <summary>
/// An operation: <c>VERB /path</c> for REST, as APIExamples v1alpha1 indexes it (PRD §5), <c>SUBSCRIBE channel</c> for an API of
/// events, <c>QUERY film</c> or <c>MUTATION addReview</c> for GraphQL. Shared kernel.
/// </summary>
public sealed record OperationKey(string Value)
{
    private const string Query = "QUERY ";
    private const string Mutation = "MUTATION ";

    /// <summary>
    /// The key as an APIExamples file writes it: itself, but the name alone of a query or of a mutation of GraphQL (<c>film</c>),
    /// the only one Microcks attaches examples to. <c>QUERY /films</c>, a call of OpenAPI 3.2, stays as it is.
    /// </summary>
    public string InExamplesFile() => GraphQlName(Query) ?? GraphQlName(Mutation) ?? Value;

    /// <summary>The key of the query, or of the <paramref name="mutation"/>, a file names so; the name as it is when no GraphQL API gives such a name.</summary>
    public static OperationKey OfGraphQl(string name, bool mutation) => new(IsName(name) ? (mutation ? Mutation : Query) + name : name);

    /// <summary>
    /// Whether an example of a file read under that key is of this operation: a file names a method of a gRPC service by its name alone, which is
    /// then read as a query (<see cref="OfGraphQl"/>).
    /// </summary>
    public bool IsReadAs(OperationKey read) => read == this || read.InExamplesFile() == Value;

    private string? GraphQlName(string verb) =>
        Value.StartsWith(verb, StringComparison.Ordinal) && IsName(Value[verb.Length..]) ? Value[verb.Length..] : null;

    private static bool IsName(string text) =>
        text.Length > 0 && !char.IsAsciiDigit(text[0]) && text.All(character => char.IsAsciiLetterOrDigit(character) || character == '_');
}
