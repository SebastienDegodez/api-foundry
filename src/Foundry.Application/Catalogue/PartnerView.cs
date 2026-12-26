using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The document <c>partenaire:&lt;company&gt;</c> a pass writes for one partner company (FR-601, FR-607, NFR-02): its view of
/// the catalogue, the APIs open to it, and the open part of each of them, the operations its contract describes and its
/// verified examples. The page of an operation, its Markdown and the index of the « Portail partenaires » are all read from
/// it alone, never from the internal view.
/// </summary>
public sealed record PartnerView(PartnerCatalogue Catalogue, IReadOnlyList<PartnerApiContent> Contents)
{
    /// <summary>A view with no open part kept, as written before the open part was.</summary>
    public PartnerView(PartnerCatalogue catalogue)
        : this(catalogue, [])
    {
    }

    /// <summary>
    /// The open part of the API of this name; none otherwise, as for a view written before the open part was. A pass keeps
    /// the open part of the APIs of the view alone, so an API not open to the company has none.
    /// </summary>
    public PartnerApiContent? Content(ApiName api) => Contents.FirstOrDefault(content => content.Api == api);

    /// <summary>What the company reads of it now (A4.2): nothing of an API that may not be shown, neither its open part nor its notices.</summary>
    public PartnerView Showing(ApisShownOutside shown) => new(Catalogue.Showing(shown), [.. Contents.Where(content => shown.Hold(content.Api))]);
}

/// <summary>
/// The open part of an API for a partner company (FR-607, FR-104): what its contract says of it and of its operations, the
/// fields of their requests with their type and rules, and its verified examples; nothing of a team.
/// </summary>
public sealed record PartnerApiContent(ApiName Api, CatalogueOperationDescription Contract, PartnerExamples Examples)
{
    /// <summary>The breaking changes of the open part whose guide is published, version by version, the most recent first (FR-609); none in a document written before they were.</summary>
    public IReadOnlyList<PartnerVersionChanges> Changes { get; init; } = [];

    /// <summary>The names a partner reads of it: its own, its operations, by their <c>operationId</c>, their path and each part of it, and their fields.</summary>
    internal IEnumerable<string> Names() => Contract.Operations.SelectMany(operation => (string[])
        [operation.Key, .. operation.Key.Split([' ', '/'], StringSplitOptions.RemoveEmptyEntries), operation.Name, .. operation.Fields.Select(field => field.Name)]).Append(Api.Value);

    /// <summary>The operation of the contract a page names so (its <c>operationId</c>, else its verb and path); none otherwise.</summary>
    public CatalogueOperation? Operation(string name) => Contract.Operations.FirstOrDefault(operation => operation.Name == name);

    /// <summary>The notices of these changes.</summary>
    public IEnumerable<PartnerNotice> Notices() => Changes.SelectMany(version => version.Notices(Api));
}
