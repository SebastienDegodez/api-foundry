using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadApiGuideQuery"/>: the guide the last pass kept, with the refusals of <see cref="ReadApiGuidesUseCase"/>, and
/// <see cref="ApiGuideNotFoundException"/> when the API has no such guide.
/// </summary>
public sealed class ReadApiGuideUseCase(IKeptCatalogueGateway catalogue, IKeptApiGuidesGateway guides, IUserAuthorization authorization)
{
    public async Task<ApiGuideViewModel> HandleAsync(ReadApiGuideQuery query, CancellationToken cancellationToken)
    {
        var owner = await TeamWordsReaders.OwnerForAsync(catalogue, authorization, query.Api, cancellationToken);
        var guide = (await guides.OfAsync(query.Api, cancellationToken)).Called(query.Guide) ?? throw new ApiGuideNotFoundException(query.Api, query.Guide);
        return new ApiGuideViewModel(owner, GuideOutlineViewModel.Of(guide), guide.Text.Written);
    }
}
