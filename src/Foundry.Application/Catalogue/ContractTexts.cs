namespace Foundry.Application.Catalogue;

/// <summary>
/// The texts a contract writes beside what makes its shape (FR-602, FR-607): what a person outside the company may read of it is
/// judged on them, one by one, and one that names what may not be read is left out whole. The paths, the statuses, the names of the
/// operations and of the fields, the kinds of the types and the bounds are no such text: without them the contract says something else.
/// </summary>
internal static class ContractTexts
{
    /// <summary>This contract without the texts <paramref name="hidden"/> tells.</summary>
    internal static CatalogueOperationDescription Without(this CatalogueOperationDescription contract, Predicate<string> hidden) => contract with
    {
        Operations = [.. contract.Operations.Select(operation => operation.Without(hidden))],
        Description = Left(contract.Description, hidden),
        License = Left(contract.License?.Text, hidden) is null ? null : contract.License,
        Answers = [.. contract.Answers.Select(answer => answer.Without(hidden))],
    };

    /// <summary>The operation without these texts; its accesses are left out together, when one names it.</summary>
    internal static CatalogueOperation Without(this CatalogueOperation operation, Predicate<string> hidden)
    {
        var silent = AccessWords.NamesIn(operation.Security ?? []).Any(hidden.Invoke);
        return operation with
        {
            Group = Left(operation.Group, hidden),
            Security = silent ? null : operation.Security,
            SecurityOptional = !silent && operation.SecurityOptional,
            Fields = [.. operation.Fields.Select(field => field.Without(hidden))],
            Description = Left(operation.Description, hidden),
        };
    }

    /// <summary>The response without these texts.</summary>
    internal static CatalogueAnswer Without(this CatalogueAnswer answer, Predicate<string> hidden) => answer.Body is not { } body ? answer : answer with
    {
        Body = body with { Fields = [.. body.Fields.Select(field => field.Without(hidden))], Description = Left(body.Description, hidden) },
    };

    /// <summary>
    /// The texts of this contract, each by what is judged of it: the names its accesses write, the values of a field, else the text
    /// itself. A group is one text, however many operations bear it.
    /// </summary>
    internal static IEnumerable<IReadOnlyList<string>> Of(CatalogueOperationDescription contract) =>
    [
        .. Written([contract.Description, contract.License?.Text, .. contract.Operations.Select(operation => operation.Group).Distinct()]),
        .. Written(contract.Operations.Select(operation => operation.Description)),
        .. contract.Operations.Select(operation => operation.Security).OfType<IReadOnlyList<string>>().Select(accesses => (IReadOnlyList<string>)[.. AccessWords.NamesIn(accesses)]),
        .. Written(contract.Answers.Select(answer => answer.Body?.Description)),
        .. contract.Operations.SelectMany(operation => operation.Fields).Concat(contract.Answers.SelectMany(answer => answer.Body?.Fields ?? [])).SelectMany(Of),
    ];

    /// <summary>What the contract writes of a field beside its name, its values as one text: one that may not be read hides them all.</summary>
    internal static IEnumerable<IReadOnlyList<string>> Of(CatalogueField field) =>
        [.. field.Rules.Values.Count > 0 ? [field.Rules.Values] : (IReadOnlyList<string>[])[], .. Written([field.Rules.Pattern, field.Type.Format, field.Type.Unit, .. field.Meaning?.Texts() ?? []])];

    /// <summary>
    /// The names who reads this contract reads anyway, since they make its shape: its operations, by their <c>operationId</c>, their path and
    /// each part of it, and the fields of their requests and of their responses.
    /// </summary>
    internal static IEnumerable<string> NamesIn(CatalogueOperationDescription contract) =>
    [
        .. contract.Operations.SelectMany(operation => (string[])[operation.Key, .. operation.Key.Split([' ', '/'], StringSplitOptions.RemoveEmptyEntries), operation.Name]),
        .. contract.Operations.SelectMany(operation => operation.Fields).Concat(contract.Answers.SelectMany(answer => answer.Body?.Fields ?? [])).Select(field => field.Name),
    ];

    private static CatalogueField Without(this CatalogueField field, Predicate<string> hidden) => field with
    {
        Type = field.Type with { Format = Left(field.Type.Format, hidden), Unit = Left(field.Type.Unit, hidden) },
        Rules = field.Rules with { Values = field.Rules.Values.Any(hidden.Invoke) ? [] : field.Rules.Values, Pattern = Left(field.Rules.Pattern, hidden) },
        Meaning = field.Meaning?.Without(hidden),
    };

    private static string? Left(string? text, Predicate<string> hidden) => text is not null && hidden(text) ? null : text;

    private static IEnumerable<IReadOnlyList<string>> Written(IEnumerable<string?> texts) => texts.OfType<string>().Select(text => (IReadOnlyList<string>)[text]);
}
