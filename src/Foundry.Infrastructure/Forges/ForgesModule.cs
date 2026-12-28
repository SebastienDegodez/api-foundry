using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.GitHub;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// Composition of the forges, GitHub and Azure DevOps: the GitHub App (<c>foundry.github-app.id</c>,
/// <c>foundry.github-app.private-key-path</c>, <c>foundry.github.url</c>, <c>foundry.github.timeout</c>) and the Azure
/// DevOps token (<c>foundry.azure-devops.token-path</c>, <c>foundry.azure-devops.token-kind</c>,
/// <c>foundry.azure-devops.url</c>, <c>foundry.azure-devops.timeout</c>), each none when unset (every read and pull
/// request of that forge then unavailable), routed by the forge of each repository. A bad setting stops the start.
/// Registered with <c>TryAdd</c>: one composition, whichever feature asks first.
/// </summary>
public static class ForgesModule
{
    public static IServiceCollection AddForgesModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(_ => GitHubOf(configuration));
        services.TryAddSingleton(_ => AzureDevOpsOf(configuration));
        // EP-007: the issuers of the pipelines of Azure DevOps, whether or not Foundry has a token there; a bad address stops the start.
        var pipelinesIssuer = AzureDevOpsIssuers.PlatformOf(configuration);
        services.TryAddSingleton(_ => new AzureDevOpsIssuers(pipelinesIssuer, new ConsoleForgeLog()));
        services.TryAddSingleton<IForgeIssuersGateway>(provider => provider.GetRequiredService<AzureDevOpsIssuers>());
        services.TryAddSingleton<IForgeKeysGateway>(provider => provider.GetRequiredService<AzureDevOpsIssuers>());
        services.TryAddSingleton(provider => RoutesOf(provider.GetRequiredService<GitHubAccess>(), provider.GetRequiredService<AzureDevOpsAccess>()));
        services.TryAddSingleton<IRepositoryContractsGateway>(provider => provider.GetRequiredService<ForgeRoutes>());
        services.TryAddSingleton<IRepositoryContractFilesGateway>(provider => provider.GetRequiredService<ForgeRoutes>());
        services.TryAddSingleton<IPullRequestForgeGateway>(provider => provider.GetRequiredService<ForgeRoutes>());
        services.TryAddSingleton<IRepositoryPullRequestsGateway>(provider => provider.GetRequiredService<ForgeRoutes>());
        services.TryAddSingleton<IForgePullRequestUpdates>(provider => new ForgeUpdateRoutes(new Dictionary<Forge, IForgePullRequestUpdates>
        {
            [Forge.GitHub] = provider.GetRequiredService<GitHubAccess>().Updates,
            [Forge.AzureDevOps] = provider.GetRequiredService<AzureDevOpsAccess>().Updates,
        }));
        services.TryAddSingleton<ISdkRepositoryForgesGateway>(provider => SdkRepositoriesOf(provider.GetRequiredService<GitHubAccess>(), provider.GetRequiredService<AzureDevOpsAccess>()));
        // FR-604: the sandbox repository of the mocks of the partners, on GitHub alone for now.
        services.TryAddSingleton<ISandboxRepositoryForgeGateway>(provider => provider.GetRequiredService<GitHubAccess>().Sandbox ?? new NoSandboxForge());
        // EP-007: the repositories whose pipeline reads a contract, on GitHub alone for now.
        services.TryAddSingleton(provider => provider.GetRequiredService<GitHubAccess>().Pipelines ?? new NoPipelineRepositories());
        services.TryAddSingleton<ISandboxRepositoryStateGateway>(provider => provider.GetRequiredService<ISandboxRepositoryForgeGateway>());
        return services;
    }

    /// <summary>The forges an SDK repository is initialised on (EP-007): GitHub with a GitHub App, Azure DevOps with a token.</summary>
    internal static IReadOnlyDictionary<Forge, ISdkRepositoryForge> SdkForgesOf(GitHubAccess gitHub, AzureDevOpsAccess azureDevOps) =>
        Configured((Forge.GitHub, gitHub.SdkInitialisations), (Forge.AzureDevOps, azureDevOps.SdkInitialisations));

    /// <summary>The forges a contract is followed on, and the CI of an SDK repository started (EP-007): GitHub with a GitHub App, Azure DevOps with a token.</summary>
    internal static IReadOnlyDictionary<Forge, ISdkContractForge> SdkContractForgesOf(GitHubAccess gitHub, AzureDevOpsAccess azureDevOps) =>
        Configured((Forge.GitHub, gitHub.SdkContracts), (Forge.AzureDevOps, azureDevOps.SdkContracts));

    /// <summary>The forges what the teams write beside their contracts is read on: GitHub with a GitHub App, Azure DevOps with a token.</summary>
    internal static IReadOnlyDictionary<Forge, IRepositoryFilesForge> FilesForgesOf(GitHubAccess gitHub, AzureDevOpsAccess azureDevOps) =>
        Configured((Forge.GitHub, gitHub.BesideContracts), (Forge.AzureDevOps, azureDevOps.BesideContracts));

    /// <summary>The address every issuer of the pipelines of Azure DevOps begins with, without its closing slash (EP-007): it only tells such a token from another one.</summary>
    public static string AzureDevOpsPipelinesIssuerOf(IConfiguration configuration) => AzureDevOpsIssuers.PlatformOf(configuration);

    /// <summary>
    /// Who signs the OIDC tokens of the CI of the SDK repositories, and the public address of Foundry they are for (EP-007); none
    /// when no such token is to be accepted.
    /// </summary>
    public static (string Issuer, string Audience)? SdkPipelineTokensOf(IConfiguration configuration) =>
        GitHubWorkflows.Of(configuration) is { } workflows ? (workflows.Issuer, workflows.Foundry) : null;

    private static SdkRepositoryForgeRoutes SdkRepositoriesOf(GitHubAccess gitHub, AzureDevOpsAccess azureDevOps) =>
        new(Configured((Forge.GitHub, gitHub.SdkRepositories), (Forge.AzureDevOps, azureDevOps.SdkRepositories)));

    /// <summary>The adapters of the forges that have one, by forge.</summary>
    private static Dictionary<Forge, T> Configured<T>(params (Forge Forge, T? Adapter)[] forges)
        where T : class => forges.Where(forge => forge.Adapter is not null).ToDictionary(forge => forge.Forge, forge => forge.Adapter!);

    private static GitHubAccess GitHubOf(IConfiguration configuration)
    {
        if (FoundrySettings.Text(configuration, "foundry.github-app.id") is not { Length: > 0 } appId)
        {
            return GitHubAccess.None();
        }

        var key = FoundrySettings.Text(configuration, "foundry.github-app.private-key-path") is { Length: > 0 } path
            ? GitHubAppKey.FromFile(appId, path)
            : throw new InvalidOperationException("foundry.github-app.private-key-path is required with foundry.github-app.id");
        return GitHubAccess.Of(Address(configuration, "foundry.github.url", "https://api.github.com"),
            FoundrySettings.Duration(configuration, "foundry.github.timeout", "5s"), key);
    }

    private static AzureDevOpsAccess AzureDevOpsOf(IConfiguration configuration) =>
        FoundrySettings.Text(configuration, "foundry.azure-devops.token-path") is { Length: > 0 } tokenPath
            ? AzureDevOpsAccess.Of(Address(configuration, "foundry.azure-devops.url", "https://dev.azure.com"),
                FoundrySettings.Duration(configuration, "foundry.azure-devops.timeout", "5s"),
                AzureDevOpsToken.FromFile(tokenPath, FoundrySettings.Text(configuration, "foundry.azure-devops.token-kind") ?? "pat"))
            : AzureDevOpsAccess.None();

    private static ForgeRoutes RoutesOf(GitHubAccess gitHub, AzureDevOpsAccess azureDevOps) => new(
        new Dictionary<Forge, IRepositoryContractsGateway> { [Forge.GitHub] = gitHub.Contracts, [Forge.AzureDevOps] = azureDevOps.Contracts },
        new Dictionary<Forge, IPullRequestForgeGateway> { [Forge.GitHub] = gitHub.PullRequests, [Forge.AzureDevOps] = azureDevOps.PullRequests },
        new Dictionary<Forge, IRepositoryContractFilesGateway> { [Forge.GitHub] = gitHub.Files, [Forge.AzureDevOps] = azureDevOps.Files },
        new Dictionary<Forge, IRepositoryPullRequestsGateway> { [Forge.GitHub] = gitHub.PullRequestReads, [Forge.AzureDevOps] = azureDevOps.PullRequestReads });

    private static Uri Address(IConfiguration configuration, string name, string standard) =>
        new(FoundrySettings.Text(configuration, name) is { Length: > 0 } address ? address : standard);
}
