using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Messages;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="ISdkInitialisationsGateway"/> (EP-007), forge-neutral: a repository is reached by the
/// <see cref="ISdkRepositoryForge"/> of its forge, none for a forge Foundry does not serve SDK repositories on
/// (<see cref="SdkRepositoryForgeNotServedException"/>). Its state: autonomous when its default branch holds the manifest
/// <c>.foundry/manifest.json</c>, on the version of the contract it names; initialising while a pull request is open from the
/// branch of the initialisation; to initialise otherwise. The pull request of an initialisation: its files and the manifest,
/// titled « Initialiser le SDK .NET d'acme-payments 2.3.0 » and described in the pull request language of the owner team.
/// The manifest names the API, the language, the version of the contract and of Kiota, the initialisation, and who owns each
/// path; it holds no secret.
/// </summary>
internal sealed class ForgeSdkInitialisations(IReadOnlyDictionary<Forge, ISdkRepositoryForge> forges, ITeamSpaceSettings settings) : ISdkInitialisationsGateway
{
    public const string ManifestPath = ".foundry/manifest.json";

    private const string Vowels = "aeiouyAEIOUY";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    public async Task<SdkRepositoryState> StateOfAsync(SdkRepository repository, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        var forge = ForgeOf(repository.Repository);
        if (await forge.FileOnDefaultBranchAsync(repository.Repository, ManifestPath, cancellationToken).ConfigureAwait(false) is { } manifest
            && ContractOf(manifest) is { } contract)
        {
            return SdkRepositoryState.Autonomous(contract);
        }

        return await forge.OpenFromAsync(repository.Repository, SdkInitialisation.BranchOf(repository.Target.Language), cancellationToken).ConfigureAwait(false) is { } open
            ? SdkRepositoryState.Initializing(open)
            : SdkRepositoryState.ToInitialize;
    }

    public async Task OpenAsync(SdkInitialisationId id, SdkInitialisation initialisation, TeamSpaceId owner, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(initialisation);
        var forge = ForgeOf(initialisation.Repository.Repository);
        var bundle = MessageBundle.For(Language.PreferredAmong([await settings.PullRequestLanguageOfAsync(owner, cancellationToken).ConfigureAwait(false)]));
        var build = initialisation.Manifest.Build;
        var (api, version, stack) = (build.Contract.Name.Value, build.Contract.Version.Value, LanguageName(initialisation.Repository.Target.Language));
        var title = bundle.Text(Vowels.Contains(api[0], StringComparison.Ordinal) ? "pr.sdkInit.title.elided" : "pr.sdkInit.title", stack, api, version);
        var body = bundle.Text("pr.sdkInit.body", stack, api, version, build.Generator.Value, initialisation.Project.Generated, initialisation.Project.Custom, ManifestPath);
        var files = initialisation.Manifest.Files.All.Append(new SdkFile(ManifestPath, Manifest(id, initialisation)));
        await forge.OpenAsync(initialisation.Repository.Repository, new SdkPullRequest(initialisation.Branch, title, body, [.. files]), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The name of the stack of a language, as the button and the title name it: <c>.NET</c>.</summary>
    internal static string LanguageName(ClientLanguage language) => language == ClientLanguage.CSharp ? ".NET" : language.Value;

    private ISdkRepositoryForge ForgeOf(RepositoryName repository) =>
        forges.GetValueOrDefault(repository.Forge) ?? throw new SdkRepositoryForgeNotServedException(repository.Forge);

    private static string Manifest(SdkInitialisationId id, SdkInitialisation initialisation)
    {
        var build = initialisation.Manifest.Build;
        var files = initialisation.Manifest.Entries(initialisation.Project).Select(entry => (JsonNode)new JsonObject
        {
            ["path"] = entry.Path,
            ["owner"] = entry.Ownership == SdkOwnership.Generated ? "generated" : "createdOnce",
        });
        return new JsonObject
        {
            ["api"] = build.Contract.Name.Value,
            ["language"] = initialisation.Repository.Target.Language.Value,
            ["contract"] = build.Contract.Version.Value,
            ["generator"] = new JsonObject { ["name"] = ReadClientGeneratorUseCase.Generator, ["version"] = build.Generator.Value },
            ["initialisation"] = id.Text,
            ["files"] = new JsonArray([.. files]),
        }.ToJsonString(Indented) + "\n";
    }

    /// <summary>The version of the contract a manifest names; none for a text that is not one.</summary>
    private static ApiVersion? ContractOf(string manifest)
    {
        try
        {
            return JsonNode.Parse(manifest)?["contract"]?.GetValue<string>() is { Length: > 0 } version ? new ApiVersion(version) : null;
        }
        catch (Exception unreadable) when (unreadable is JsonException or InvalidOperationException or FormatException or ArgumentException)
        {
            return null;
        }
    }
}
