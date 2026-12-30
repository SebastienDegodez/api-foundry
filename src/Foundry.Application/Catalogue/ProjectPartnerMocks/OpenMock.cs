using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What the mocks of an API are written from, the same for every company: the text of its contract, its open part, and the
/// requests and the responses of its reviewed examples. What a company may read of the examples is its own
/// (<see cref="KnownNames"/>).
/// </summary>
internal sealed record OpenMock(ApiIdentity Api, string Contract, MaskedDescription Open, OpenExamples Examples)
{
    /// <summary>The files of the mock of the company of this view; none when they cannot be written.</summary>
    internal PartnerMockFiles? WrittenFor(PartnerCatalogue view, KnownNames names, IPartnerMockContracts contracts)
    {
        var content = new PartnerApiContent(Api.Name, Open.Shown(), PartnerExamples.Of([]));
        var internals = names.KeptFrom(view, content.Names());
        return contracts.Written(new PartnerMockSource(PartnerMockName.Of(Api.Name, view.Company), Api.Version, Contract, Open.OfMock(Examples, internals), internals.ToldBy,
            Open.TypeNames(names.KeptFrom(view, []), internals, names.ReadBy(view))));
    }
}

/// <summary>The verified examples of an API, and the requests kept of its reviewed ones.</summary>
internal sealed record OpenExamples(PartnerExamples Verified, IReadOnlyList<ImportedExampleRequest> Requests);

/// <summary>Reads what the mocks of an API are written from.</summary>
internal static class OpenMocks
{
    /// <summary>This API but what these masks hide; none for an API without OpenAPI contract, or when no pass kept the text of this version.</summary>
    internal static async Task<OpenMock?> ReadAsync(IPartnerMockProjectionSources sources, CatalogueEntry entry, PartnerMasks masks, CancellationToken cancellationToken)
    {
        var api = entry.Api.Identity;
        return entry.Api.HasOpenApiContract() && await sources.ContractTextOfAsync(api, cancellationToken) is { } text && await MaskedDescriptions.ReadAsync(sources, entry, masks, cancellationToken) is { } open
            ? new OpenMock(api, text, open, new OpenExamples(PartnerExamples.VerifiedIn(entry.Examples), await sources.ExampleRequestsOfAsync(api, cancellationToken)))
            : null;
    }
}
