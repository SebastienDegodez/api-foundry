namespace Foundry.Application.Catalogue;

/// <summary>
/// A response of an operation as its page reads it (FR-103): its status as the contract writes it, whether Foundry could read its
/// content, the type of that content, none for a response declared without content, and its fields with their type and rules, those
/// of one item when it is a list, named without the list (<c>id</c>).
/// </summary>
public sealed record OperationAnswerViewModel(string Status, bool Readable, CatalogueFieldType? Type, IReadOnlyList<CatalogueField> Fields)
{
    private const string OfItems = "[].";

    /// <summary>What the contract says of the response, as written; none when it gives none.</summary>
    public string? Description { get; init; }

    /// <summary>The responses kept of this operation, in the order of the contract; none when they were kept before what they carry was.</summary>
    internal static IReadOnlyList<OperationAnswerViewModel>? Of(CatalogueOperation operation, IEnumerable<CatalogueAnswer> kept)
    {
        List<OperationAnswerViewModel> answers = [.. kept.Where(answer => answer.Operation == operation.Key && answer.Body is not null).Select(answer => Of(answer.Status, answer.Body!))];
        return answers.Count > 0 || operation.Responses is { Count: 0 } ? answers : null;
    }

    private static OperationAnswerViewModel Of(string status, CatalogueAnswerBody body) =>
        new(status, body.Readable, body.Type, [.. body.Fields.Select(InItsAnswer)]) { Description = body.Description };

    private static CatalogueField InItsAnswer(CatalogueField field) =>
        field.Name.StartsWith(OfItems, StringComparison.Ordinal) ? field with { Name = field.Name[OfItems.Length..] } : field;
}
