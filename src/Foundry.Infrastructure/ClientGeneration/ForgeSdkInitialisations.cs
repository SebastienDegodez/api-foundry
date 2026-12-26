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
/// (<see cref="SdkRepositoryForgeNotServedException"/>). Its state, from one read of the repository: autonomous when its
/// default branch holds the manifest <c>.foundry/manifest.json</c>, on the version of the contract it names, with the
/// regeneration a pull request proposes, on the version the manifest of its branch names; initialising
/// while a pull request is open from the branch of the initialisation; to initialise otherwise; unknown when its forge is not
/// served, does not answer, or Foundry's application cannot read the repository. Its address: its page on GitHub
/// (<paramref name="gitHub"/>, <c>https://github.com/</c> or the web address of a GitHub Enterprise Server), or on Azure DevOps.
/// The pull request of an initialisation: its files and the manifest, titled « Initialiser le SDK .NET d'acme-payments
/// 2.3.0 » and described in the pull request language of the owner team (<see cref="SdkManifestJson"/> for the manifest).
/// </summary>
internal sealed class ForgeSdkInitialisations(IReadOnlyDictionary<Forge, ISdkRepositoryForge> forges, ITeamSpaceSettings settings, Uri gitHub) : ISdkInitialisationsGateway
{
    public const string ManifestPath = SdkManifestJson.Path;

    private const string Vowels = "aeiouyAEIOUY";

    private static readonly Uri AzureDevOps = new("https://dev.azure.com/");

    public async Task<SdkRepositoryState> StateOfAsync(SdkRepository repository, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        if (forges.GetValueOrDefault(repository.Repository.Forge) is not { } forge)
        {
            return SdkRepositoryState.Unknown;
        }

        SdkRepositoryReading? reading;
        try
        {
            var language = repository.Target.Language;
            reading = await forge.ReadAsync(repository.Repository, ManifestPath, new SdkBranches(SdkInitialisation.BranchOf(language), SdkRegenerationBranch.Of(language)), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (SdkRepositoryForgeUnavailableException)
        {
            return SdkRepositoryState.Unknown;
        }

        return reading switch
        {
            null => SdkRepositoryState.Unknown,
            { Manifest: { } manifest } when SdkManifestJson.ContractOf(manifest) is { } contract => SdkRepositoryState.Autonomous(contract, RegenerationOf(reading.Regeneration)),
            { OpenPullRequest: { } open } => SdkRepositoryState.Initializing(open),
            _ => SdkRepositoryState.ToInitialize,
        };
    }

    /// <summary>The regeneration a pull request proposes; none when the manifest of its branch names no contract.</summary>
    private static SdkRegenerationOpen? RegenerationOf(SdkRegenerationReading? reading) =>
        reading is { Manifest: { } manifest, PullRequest: var open } && SdkManifestJson.ContractOf(manifest) is { } contract ? new SdkRegenerationOpen(contract, open) : null;

    public Uri AddressOf(RepositoryName repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        if (repository.Forge == Forge.GitHub)
        {
            return new Uri(gitHub, repository.Value);
        }

        var segments = repository.Value.Split('/');
        return new Uri(AzureDevOps, string.Join('/', segments[0], segments[1], "_git", segments[2]));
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
        var files = initialisation.Manifest.Files.All.Append(new SdkFile(ManifestPath, SdkManifestJson.Of(id, initialisation)));
        await forge.OpenAsync(initialisation.Repository.Repository, new SdkPullRequest(initialisation.Branch, title, body, [.. files],
            run => OfRun(bundle, initialisation.Repository.Repository, run)), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The name of the stack of a language, as the button and the title name it: <c>.NET</c>.</summary>
    internal static string LanguageName(ClientLanguage language) => language == ClientLanguage.CSharp ? ".NET" : language.Value;

    /// <summary>
    /// The end of the body on Azure DevOps: the pipeline Foundry ran and its run, which nothing else on the pull request leads to,
    /// what it does not do yet, and the two rights the build identity of the project needs for it.
    /// </summary>
    private static string OfRun(MessageBundle bundle, RepositoryName repository, Uri run)
    {
        var segments = repository.Value.Split('/');
        return "\n\n" + bundle.Text("pr.sdkInit.azureDevOps", segments[1] + " Build Service (" + segments[0] + ")", run);
    }

    private ISdkRepositoryForge ForgeOf(RepositoryName repository) =>
        forges.GetValueOrDefault(repository.Forge) ?? throw new SdkRepositoryForgeNotServedException(repository.Forge);
}
