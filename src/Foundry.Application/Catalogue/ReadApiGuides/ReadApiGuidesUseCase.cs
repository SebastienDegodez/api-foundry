using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadApiGuidesQuery"/>: the guides the last pass kept, for whoever sees the API and every API that shares its folder; none for anyone else. An API the person does not see is refused as an
/// unknown one (<see cref="ApiNotInCatalogueException"/>), and one no team owns with <see cref="ApiWithoutOwnerException"/>.
/// </summary>
public sealed class ReadApiGuidesUseCase(IKeptCatalogueGateway catalogue, IKeptApiGuidesGateway guides, IUserAuthorization authorization)
{
    public async Task<ApiGuidesViewModel> HandleAsync(ReadApiGuidesQuery query, CancellationToken cancellationToken)
    {
        var read = await GuideReaders.GuidesForAsync(catalogue, guides, authorization, query.Api, cancellationToken);
        var outlines = new ApiGuidesViewModel(read.Owner, [.. read.Guides.Guides.Select(GuideOutlineViewModel.Of)], null, false);
        return read.Owner.FirstTeamAmong(authorization.TeamSpaces()) is null
            ? outlines
            : outlines with { LeftOut = GuidesLeftOutViewModel.Of(read.Guides.LeftOut), SharedWithPrivate = read.SharedWithPrivate && outlines.Guides.Count > 0 };
    }
}
