using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// An API as a pass read it: its entry, and what Foundry told of its last change. It tells beside its operations what the points of the
/// API count: what the pass could not read stays as the last one that could told it, for the same version, and is not told when none did.
/// </summary>
internal sealed record ApiInPass(CatalogueEntry Entry, LastChange LastChange)
{
    /// <summary>These operations, with what this pass tells of them, <paramref name="before"/> being what is kept for this version.</summary>
    internal CatalogueOperationDescription Told(
        CatalogueOperationDescription described, IReadOnlyList<ImportedExampleRequest>? imported, CatalogueOperationDescription? before)
    {
        var reviewed = Entry.Examples.ReadWhole ? imported?.Where(request => Entry.Examples.HasReviewed(request.ExampleOf())).ToList() : null;
        return described with
        {
            Operations = [.. described.Operations.Select(Covered)],
            Compared = Entry.Divergences.Check switch
            {
                null => before?.Compared ?? CatalogueTrafficComparison.Never,
                { Reading.Whole: true } check => new CatalogueTrafficComparison(check.CheckedAt, check.AreSettled()),

                // It was compared, nobody can tell how it ended: never the state of an API without traffic.
                _ => before?.Compared is { At: not null } last ? last : null,
            },
            ChangesTold = LastChange switch
            {
                LastChange.None => null,
                LastChange.Told => true,
                LastChange.NotTold => before?.ChangesTold ?? false,
                _ => before?.ChangesTold,
            },
        };

        CatalogueOperation Covered(CatalogueOperation operation)
        {
            var kept = before?.Operations.FirstOrDefault(former => former.Key == operation.Key);
            return operation with { Mocked = Holds(imported, operation) ?? kept?.Mocked, Reviewed = Holds(reviewed, operation) ?? kept?.Reviewed };
        }
    }

    /// <summary>Whether one of these requests is of this operation; not told without them.</summary>
    private static bool? Holds(IReadOnlyList<ImportedExampleRequest>? requests, CatalogueOperation operation) =>
        requests?.Any(request => request.Operation == operation.Key);
}
