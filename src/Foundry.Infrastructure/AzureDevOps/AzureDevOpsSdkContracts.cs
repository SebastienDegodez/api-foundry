using System.Text.RegularExpressions;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// The contracts SDK repositories are regenerated from, on Azure Repos, and the start of the regeneration of those of Azure DevOps, as Foundry's
/// identity (EP-007). It reads the last commits that changed the file (<c>GET …/commits?searchCriteria.itemPath=…</c>) and its bytes at one of them
/// (<c>GET …/items?path=…&amp;versionDescriptor.versionType=commit</c>). It starts a regeneration by a run of the pipeline of
/// <see cref="SdkPipelineFile.Regeneration"/> on the default branch, found or created (<see cref="AzureDevOpsSdkPipelines"/>); its parameters name the
/// repository and the commit of the contract, never a token. What a repository is known by is the identifier of its organisation
/// (<c>GET …/_apis/connectionData</c>), its <c>id</c>, its <c>defaultBranch</c> and the identifier of its pipeline of the regeneration. A
/// repository the identity does not see or may not read is read as none; a token Azure DevOps refuses as a whole says nothing of a repository:
/// it is <see cref="SdkRepositoryForgeUnavailableException"/>, as no answer is.
/// </summary>
internal sealed partial class AzureDevOpsSdkContracts(AzureDevOpsApi api) : ISdkContractForge
{
    /// <summary>The parameters of the pipeline that name the contract to regenerate from.</summary>
    public const string RepositoryParameter = "contractRepository";

    public const string CommitParameter = "contractCommit";

    /// <summary>The commits looked at for the version Microcks imported: a contract that changed more since is found at the next one.</summary>
    private const string Recent = "10";

    private const string Tags = "refs/tags/";

    public Task<IReadOnlyList<ContractCommit>> CommitsOfAsync(ContractSource source, string? revision, CancellationToken cancellationToken) => ReadAsync<IReadOnlyList<ContractCommit>>(async () =>
    {
        var listed = await api.GetAsync(PathOf(source.Repository) + "/commits?searchCriteria.itemPath=" + ItemOf(source) + On(revision) + "&searchCriteria.$top=" + Recent, cancellationToken).ConfigureAwait(false);
        return Held(listed) ? [.. listed.SucceededBody().Path("value").Elements().Select(commit => new ContractCommit(commit.Path("commitId").AsText()))] : [];
    });

    public Task<byte[]?> FileAtAsync(ContractOrigin origin, CancellationToken cancellationToken) => ReadAsync(async () =>
    {
        var (answer, bytes) = await api.GetBytesAsync(PathOf(origin.Source.Repository) + "/items?path=" + ItemOf(origin.Source)
            + "&versionDescriptor.versionType=commit&versionDescriptor.version=" + origin.Commit.Value + "&$format=octetStream", cancellationToken).ConfigureAwait(false);
        if (!Held(answer))
        {
            return null;
        }

        answer.SucceededBody();
        return bytes;
    });

    public Task StartAsync(SdkRepository repository, ContractRevision contract, CancellationToken cancellationToken) => ReadAsync(async () =>
    {
        var given = repository.Repository;
        var found = await AzureDevOpsSdkRepository.FindAsync(api, given, cancellationToken).ConfigureAwait(false) ?? throw new SdkRepositoryNotReachableException(given);
        return await new AzureDevOpsSdkPipelines(api, given, found).RunAsync(SdkPipelineFile.Regeneration, found.DefaultBranch, new Dictionary<string, string>
        {
            [RepositoryParameter] = contract.Origin.Source.Repository.Value,
            [CommitParameter] = contract.Origin.Commit.Value,
        }, cancellationToken).ConfigureAwait(false);
    });

    public Task<SdkRepositoryIdentity?> IdentityOfAsync(RepositoryName repository, CancellationToken cancellationToken) => ReadAsync(async () =>
    {
        try
        {
            if (await AzureDevOpsSdkRepository.FindAsync(api, repository, cancellationToken).ConfigureAwait(false) is not { } found || !Guid.TryParse(found.Id, out var id)
                || await OrganisationOfAsync(found, cancellationToken).ConfigureAwait(false) is not { } organisation)
            {
                return null;
            }

            var pipeline = await new AzureDevOpsSdkPipelines(api, repository, found).IdOfAsync(SdkPipelineFile.Regeneration, cancellationToken).ConfigureAwait(false);
            return new SdkRepositoryIdentity(SdkRepositoryIdentity.In(organisation, id.ToString("D")), new RegenerationBranch(found.DefaultBranch[AzureDevOpsSdkRepository.Heads.Length..], pipeline));
        }
        catch (SdkRepositoryRightMissingException)
        {
            return null;
        }
    });

    /// <summary>The identifier of the organisation that holds this repository, as its own issuer has it; none when Foundry's identity may not read it.</summary>
    private async Task<string?> OrganisationOfAsync(AzureDevOpsSdkRepository found, CancellationToken cancellationToken)
    {
        var organisation = await api.GetAsync(found.Named.ConnectionData(), cancellationToken).ConfigureAwait(false);
        return !organisation.Unreadable() && Guid.TryParse(organisation.SucceededBody().Path("instanceId").AsText(), out var id) ? id.ToString("D") : null;
    }

    private static string PathOf(RepositoryName repository) => AzureDevOpsRepository.Of(repository)!.Path();

    private static string ItemOf(ContractSource source) => Uri.EscapeDataString("/" + source.Path.Value);

    /// <summary>The tag, the commit or the branch the commits are read on; the default branch when none is named.</summary>
    private static string On(string? revision)
    {
        if (revision is null)
        {
            return string.Empty;
        }

        if (revision.StartsWith(Tags, StringComparison.Ordinal))
        {
            return VersionOf("tag", revision[Tags.Length..]);
        }

        return VersionOf(Commit().IsMatch(revision) ? "commit" : "branch", revision);
    }

    private static string VersionOf(string kind, string name) => "&searchCriteria.itemVersion.versionType=" + kind + "&searchCriteria.itemVersion.version=" + Uri.EscapeDataString(name);

    /// <summary>Whether there is something to read: not when Azure DevOps finds no such repository, file, branch or commit (400, 404), nor when the identity may not read the code (403).</summary>
    private static bool Held(AzureDevOpsAnswer answer) => !answer.Is(400) && !answer.Is(403) && !answer.Is(404);

    private static async Task<T> ReadAsync<T>(Func<Task<T>> exchange)
    {
        try
        {
            return await exchange().ConfigureAwait(false);
        }
        catch (Exception unreadable) when (unreadable is AzureDevOpsUnreachableException or SdkForgeTokenRefusedException or ContractCommitInvalidException)
        {
            throw new SdkRepositoryForgeUnavailableException(Forge.AzureDevOps, unreadable);
        }
    }

    [GeneratedRegex(@"^[0-9a-f]{40}\z")]
    private static partial Regex Commit();
}
