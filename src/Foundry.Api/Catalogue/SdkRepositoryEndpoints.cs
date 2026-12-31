using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The SDK repositories the administrators give to Foundry (EP-007): in the Administration, for an administrator only
/// (<c>NotAnAdministrator</c>, 403, the use cases checking it too), every repository given
/// (<c>GET /api/admin/sdk-repositories</c>) and the gift of one, for an API and a language
/// (<c>PUT /api/admin/sdk-repositories/{api}/{language}</c>, answered with every repository given); on the « SDK » tab of
/// the page of an API, its repositories and their state (<c>GET /api/portal/apis/{name}/sdk-repositories</c>), and the
/// initialisation of one by its owner team (<c>POST /api/portal/apis/{name}/sdk-repositories/{language}/initialisation</c>,
/// a pull request of its first code, answered with the repositories and their state). Translates
/// the request into the domain's values; the rules live in the use cases.
/// </summary>
internal static class SdkRepositoryEndpoints
{
    public static RouteGroupBuilder MapSdkRepositories(this RouteGroupBuilder api)
    {
        var administration = api.MapAdministration();
        administration.MapGet("/sdk-repositories", async (Paging paging, ListSdkRepositoriesUseCase list, CancellationToken cancellationToken) =>
            paging.Of(new SdkRepositoriesView(await list.HandleAsync(new ListSdkRepositoriesQuery(), cancellationToken)), answer => answer.Repositories, (answer, rows) => answer with { Repositories = rows }));
        // The answer is a read after the write.
        administration.MapPut("/sdk-repositories/{name}/{language}", async (HttpContext context, string name, string language, SdkRepositoryGift? gift,
            GiveSdkRepositoryUseCase give, ListSdkRepositoriesUseCase list, IHostApplicationLifetime lifetime) =>
        {
            var target = new SdkTarget(new ApiName(name), ClientLanguage.OfSdk(language));
            var repository = new RepositoryName(Forge.Named(gift?.Forge ?? Forge.GitHub.Identifier), gift?.Repository!);
            await give.HandleAsync(new GiveSdkRepositoryCommand(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(target, repository), CallerName.Of(context).Name), lifetime.ApplicationStopping);
            return new SdkRepositoriesView(await list.HandleAsync(new ListSdkRepositoriesQuery(), context.RequestAborted));
        });
        api.MapGet("/portal/apis/{name}/sdk-repositories", async (string name, ReadApiSdkRepositoriesUseCase read, CancellationToken cancellationToken) =>
            new SdkRepositoriesView(await read.HandleAsync(new ReadApiSdkRepositoriesQuery(new ApiName(name)), cancellationToken))).OfAnApiSeen();
        // The answer is a read after the write: the link to the pull request, opened now or already open.
        api.MapPost("/portal/apis/{name}/sdk-repositories/{language}/initialisation", async (HttpContext context, string name, string language,
            InitialiseSdkRepositoryUseCase initialise, ReadApiSdkRepositoriesUseCase read, IHostApplicationLifetime lifetime) =>
        {
            var target = new SdkTarget(new ApiName(name), ClientLanguage.OfSdk(language));
            await initialise.HandleAsync(new InitialiseSdkRepositoryCommand(new SdkInitialisationId(Guid.NewGuid()), target), lifetime.ApplicationStopping);
            return new SdkRepositoriesView(await read.HandleAsync(new ReadApiSdkRepositoriesQuery(target.Api), context.RequestAborted));
        }).OfAnApiSeen();
        return api;
    }
}

/// <summary>The SDK repositories given to Foundry, in the order they were given.</summary>
internal sealed record SdkRepositoriesView(IReadOnlyList<SdkRepositoryViewModel> Repositories);

/// <summary>The repository an administrator gives: its forge (<c>github</c> when none) and its name on it (<c>owner/name</c>).</summary>
internal sealed record SdkRepositoryGift(string? Forge, string? Repository);
