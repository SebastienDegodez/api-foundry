using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.GitHub;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// Composition of the forges, the part of Java's <c>FoundryApp</c> that reaches GitHub and Azure DevOps: the GitHub App
/// (<c>foundry.github-app.id</c>, <c>foundry.github-app.private-key-path</c>, <c>foundry.github.url</c>,
/// <c>foundry.github.timeout</c>) and the Azure DevOps token (<c>foundry.azure-devops.token-path</c>,
/// <c>foundry.azure-devops.token-kind</c>, <c>foundry.azure-devops.url</c>, <c>foundry.azure-devops.timeout</c>), each
/// none when unset (every read and pull request of that forge then unavailable), routed by the forge of each repository.
/// A bad setting stops the start. Registered with <c>TryAdd</c>: one composition, whichever feature asks first.
/// </summary>
public static class ForgeServices
{
    public static IServiceCollection AddFoundryForges(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(_ => GitHubOf(configuration));
        services.TryAddSingleton(_ => AzureDevOpsOf(configuration));
        services.TryAddSingleton(provider => RoutesOf(provider.GetRequiredService<GitHubAccess>(), provider.GetRequiredService<AzureDevOpsAccess>()));
        services.TryAddSingleton<IRepositoryContractsGateway>(provider => provider.GetRequiredService<ForgeRoutes>());
        services.TryAddSingleton<IRepositoryContractFilesGateway>(provider => provider.GetRequiredService<ForgeRoutes>());
        services.TryAddSingleton<IPullRequestForgeGateway>(provider => provider.GetRequiredService<ForgeRoutes>());
        return services;
    }

    /// <summary>A duration as Quarkus reads one: <c>500ms</c>, <c>5s</c>, <c>2m</c>, <c>1h</c>, a bare number of seconds, or ISO-8601 (<c>PT5S</c>).</summary>
    public static TimeSpan Duration(IConfiguration configuration, string name, TimeSpan standard)
    {
        if (FoundrySettings.Text(configuration, name)?.Trim() is not { Length: > 0 } text)
        {
            return standard;
        }

        if (text.StartsWith('P') || text.StartsWith('p'))
        {
            return System.Xml.XmlConvert.ToTimeSpan(text.ToUpperInvariant());
        }

        var (amount, unit) = text.EndsWith("ms", StringComparison.Ordinal)
            ? (text[..^2], "ms")
            : char.IsAsciiLetter(text[^1]) ? (text[..^1], text[^1..]) : (text, "s");
        var value = double.Parse(amount, NumberStyles.Float, CultureInfo.InvariantCulture);
        return unit switch
        {
            "ms" => TimeSpan.FromMilliseconds(value),
            "s" => TimeSpan.FromSeconds(value),
            "m" => TimeSpan.FromMinutes(value),
            "h" => TimeSpan.FromHours(value),
            _ => throw new ArgumentException($"{name}: {text} is no duration", nameof(name)),
        };
    }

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
            Duration(configuration, "foundry.github.timeout", TimeSpan.FromSeconds(5)), key);
    }

    private static AzureDevOpsAccess AzureDevOpsOf(IConfiguration configuration) =>
        FoundrySettings.Text(configuration, "foundry.azure-devops.token-path") is { Length: > 0 } tokenPath
            ? AzureDevOpsAccess.Of(Address(configuration, "foundry.azure-devops.url", "https://dev.azure.com"),
                Duration(configuration, "foundry.azure-devops.timeout", TimeSpan.FromSeconds(5)),
                AzureDevOpsToken.FromFile(tokenPath, FoundrySettings.Text(configuration, "foundry.azure-devops.token-kind") ?? "pat"))
            : AzureDevOpsAccess.None();

    private static ForgeRoutes RoutesOf(GitHubAccess gitHub, AzureDevOpsAccess azureDevOps) => new(
        new Dictionary<Forge, IRepositoryContractsGateway> { [Forge.GitHub] = gitHub.Contracts, [Forge.AzureDevOps] = azureDevOps.Contracts },
        new Dictionary<Forge, IPullRequestForgeGateway> { [Forge.GitHub] = gitHub.PullRequests, [Forge.AzureDevOps] = azureDevOps.PullRequests },
        new Dictionary<Forge, IRepositoryContractFilesGateway> { [Forge.GitHub] = gitHub.Files, [Forge.AzureDevOps] = azureDevOps.Files });

    private static Uri Address(IConfiguration configuration, string name, string standard) =>
        new(FoundrySettings.Text(configuration, name) is { Length: > 0 } address ? address : standard);
}
