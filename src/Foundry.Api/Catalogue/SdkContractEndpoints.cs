using System.Security.Claims;
using Foundry.Api.Security;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The contract an SDK is generated from (EP-007), for the CI of its repository, by the token its forge signs, and for the owner
/// team: which one is the last Foundry imported, or which version the one of a repository and a commit is
/// (<c>GET /api/portal/apis/{name}/sdk-repositories/{language}/contract</c>), and its text, the bytes git holds
/// (<c>GET …/contract/{commit}?repository=…</c>). Translates the request into the domain's values; the use cases decide who
/// reads what, and that only what Foundry imported is read.
/// </summary>
internal static class SdkContractEndpoints
{
    public static RouteGroupBuilder MapSdkContracts(this RouteGroupBuilder api)
    {
        const string Contract = "/portal/apis/{name}/sdk-repositories/{language}/contract";
        api.MapGet(Contract, (string name, string language, string? repository, string? commit, ClaimsPrincipal caller, ReadSdkContractUseCase read, CancellationToken cancellationToken) =>
            read.HandleAsync(new ReadSdkContractQuery(TargetOf(name, language), SdkPipelines.RunOf(caller), repository is null && commit is null ? null : ReferenceOf(repository, commit)), cancellationToken));
        api.MapGet(Contract + "/{commit}", async (string name, string language, string commit, string? repository, ClaimsPrincipal caller, ReadSdkContractFileUseCase read, CancellationToken cancellationToken) =>
            Results.Bytes((await read.HandleAsync(new ReadSdkContractFileQuery(TargetOf(name, language), SdkPipelines.RunOf(caller), ReferenceOf(repository, commit)), cancellationToken)).Content, "application/yaml"));
        return api;
    }

    private static SdkTarget TargetOf(string name, string language) => new(new ApiName(name), ClientLanguage.OfSdk(language));

    /// <summary>Contracts are followed on GitHub alone for now, so that a repository named here is one of it.</summary>
    private static ContractReference ReferenceOf(string? repository, string? commit) =>
        new(new RepositoryName(Forge.GitHub, repository ?? string.Empty), new ContractCommit(commit ?? string.Empty));
}
