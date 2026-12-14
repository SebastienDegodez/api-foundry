using System.Globalization;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// Reads, with Foundry's token, the pull requests of a repository bound to a team space (FR-301), as GitHub's are read:
/// the Anti-Corruption Layer between <see cref="IRepositoryPullRequestsGateway"/> and the Azure DevOps pull request API.
/// Reads only: the token needs no more than « Code (Read) ». Those active
/// (<c>GET .../pullrequests?searchCriteria.status=active&amp;$top=</c><see cref="PageSize"/>, drafts included, whatever
/// their target), each with its web address (the repository's <c>webUrl</c>, then <c>/pullrequest/{id}</c>) and its head
/// commit (<c>lastMergeSourceCommit</c>); the files one of them changes and does not delete at its last iteration
/// (<c>GET .../pullrequests/{id}/iterations</c>, then <c>.../iterations/{last}/changes?$top=</c><see cref="PageSize"/>),
/// that may be a contract (<c>.yaml</c>, <c>.yml</c>, <c>.json</c>), read at its head commit (Git Items, with its
/// content); and what became of one (<c>GET .../pullrequests/{id}</c>): <c>active</c> is open, <c>completed</c> merged on
/// its <c>closedDate</c>, <c>abandoned</c> closed; another status, or <c>completed</c> without a readable
/// <c>closedDate</c>, has no outcome. A repository of another forge holds none; a pull request or a repository Azure
/// DevOps does not know (404) has no outcome and no pull request. Azure DevOps not answering in time, or answering
/// an error, is <see cref="RepositoryUnavailableException"/>.
/// </summary>
internal sealed class AzureDevOpsOpenPullRequests(AzureDevOpsApi api) : IRepositoryPullRequestsGateway
{
    /// <summary>The most pull requests, and files of one, read from one answer.</summary>
    public const int PageSize = 100;

    private const string PullRequestsSegment = "/pullrequests/";

    private static readonly string[] ContractExtensions = [".yaml", ".yml", ".json"];

    public IReadOnlyList<OpenPullRequest> OpenOn(RepositoryName repository) =>
        Read<IReadOnlyList<OpenPullRequest>>(repository, [], Open);

    public IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest) =>
        Read<IReadOnlyList<PullRequestContract>>(repository, [], azure => Contracts(azure, pullRequest));

    public PullRequestOutcome? OutcomeOf(RepositoryName repository, int number) =>
        Read(repository, null, azure => Outcome(api.Get(azure.Path() + PullRequestsSegment + Number(number))));

    public async ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        await ReadAsync<IReadOnlyList<OpenPullRequest>>(repository, [], azure => OpenAsync(azure, cancellationToken)).ConfigureAwait(false);

    public async ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(
        RepositoryName repository,
        OpenPullRequest pullRequest,
        CancellationToken cancellationToken) =>
        await ReadAsync<IReadOnlyList<PullRequestContract>>(repository, [], azure => ContractsAsync(azure, pullRequest, cancellationToken)).ConfigureAwait(false);

    public async ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) =>
        await ReadAsync<PullRequestOutcome?>(repository, null, async azure =>
            Outcome(await api.GetAsync(azure.Path() + PullRequestsSegment + Number(number), cancellationToken).ConfigureAwait(false))).ConfigureAwait(false);

    private static T Read<T>(RepositoryName repository, T none, Func<AzureDevOpsRepository, T> read)
    {
        try
        {
            return AzureDevOpsRepository.Of(repository) is { } azure ? read(azure) : none;
        }
        catch (AzureDevOpsUnreachableException unreachable)
        {
            throw new RepositoryUnavailableException(Forge.AzureDevOps, unreachable);
        }
    }

    /// <summary>The asynchronous form of <see cref="Read{T}"/>: the same repository, read without blocking.</summary>
    private static async Task<T> ReadAsync<T>(RepositoryName repository, T none, Func<AzureDevOpsRepository, Task<T>> read)
    {
        try
        {
            return AzureDevOpsRepository.Of(repository) is { } azure ? await read(azure).ConfigureAwait(false) : none;
        }
        catch (AzureDevOpsUnreachableException unreachable)
        {
            throw new RepositoryUnavailableException(Forge.AzureDevOps, unreachable);
        }
    }

    private IReadOnlyList<OpenPullRequest> Open(AzureDevOpsRepository repository)
    {
        var found = api.Get(repository.Path());
        if (found.Is(404))
        {
            return [];
        }
        return OpenedOf(found.SucceededBody(), api.Get(OpenListPath(repository)).SucceededBody());
    }

    private async Task<IReadOnlyList<OpenPullRequest>> OpenAsync(AzureDevOpsRepository repository, CancellationToken cancellation)
    {
        var found = await api.GetAsync(repository.Path(), cancellation).ConfigureAwait(false);
        if (found.Is(404))
        {
            return [];
        }
        var project = found.SucceededBody();
        return OpenedOf(project, (await api.GetAsync(OpenListPath(repository), cancellation).ConfigureAwait(false)).SucceededBody());
    }

    private static string OpenListPath(AzureDevOpsRepository repository) =>
        repository.Path() + "/pullrequests?searchCriteria.status=active&$top=" + Number(PageSize);

    private static IReadOnlyList<OpenPullRequest> OpenedOf(JsonTree project, JsonTree listing)
    {
        var web = project.Path("webUrl").AsText(string.Empty);
        return [.. listing.Path("value").Elements()
            .Take(PageSize)
            .Select(pullRequest => Listed(web, pullRequest))
            .OfType<OpenPullRequest>()];
    }

    /// <summary>A pull request listed active; none when Azure DevOps gives it no number, no address or no head commit.</summary>
    private static OpenPullRequest? Listed(string web, JsonTree pullRequest)
    {
        var number = pullRequest.Path("pullRequestId").AsLong(0);
        var head = pullRequest.Path("lastMergeSourceCommit").Path("commitId").AsText(string.Empty);
        return number is > 0 and <= int.MaxValue && head.Length > 0
            && Uri.TryCreate(web + "/pullrequest/" + Number((int)number), UriKind.Absolute, out var address)
            ? new OpenPullRequest((int)number, address, head)
            : null;
    }

    private IReadOnlyList<PullRequestContract> Contracts(AzureDevOpsRepository repository, OpenPullRequest pullRequest)
    {
        var pullRequestPath = repository.Path() + PullRequestsSegment + Number(pullRequest.Number);
        var iterations = IterationsOf(api.Get(pullRequestPath + "/iterations").SucceededBody());
        if (iterations.Count == 0)
        {
            return [];
        }
        var changes = api.Get(ChangesPath(pullRequestPath, iterations));
        return [.. ChangedContractPaths(changes.SucceededBody())
            .Select(path => Contract(repository, path, pullRequest.Head))
            .OfType<PullRequestContract>()];
    }

    private async Task<IReadOnlyList<PullRequestContract>> ContractsAsync(
        AzureDevOpsRepository repository,
        OpenPullRequest pullRequest,
        CancellationToken cancellation)
    {
        var pullRequestPath = repository.Path() + PullRequestsSegment + Number(pullRequest.Number);
        var iterations = IterationsOf((await api.GetAsync(pullRequestPath + "/iterations", cancellation).ConfigureAwait(false)).SucceededBody());
        if (iterations.Count == 0)
        {
            return [];
        }
        var changes = await api.GetAsync(ChangesPath(pullRequestPath, iterations), cancellation).ConfigureAwait(false);
        var contracts = new List<PullRequestContract>();
        foreach (var path in ChangedContractPaths(changes.SucceededBody()))
        {
            if (await ContractAsync(repository, path, pullRequest.Head, cancellation).ConfigureAwait(false) is { } contract)
            {
                contracts.Add(contract);
            }
        }
        return contracts;
    }

    private static List<long> IterationsOf(JsonTree iterations) =>
        [.. iterations.Path("value").Elements().Select(iteration => iteration.Path("id").AsLong(0))];

    private static string ChangesPath(string pullRequestPath, List<long> iterations) =>
        pullRequestPath + "/iterations/" + iterations.Max().ToString(CultureInfo.InvariantCulture) + "/changes?$top=" + Number(PageSize);

    /// <summary>The contract paths one listing of changes names, the deleted ones left out.</summary>
    private static List<string> ChangedContractPaths(JsonTree changes) =>
        [.. changes.Path("changeEntries").Elements()
            .Take(PageSize)
            .Where(change => !change.Path("changeType").AsText(string.Empty).Contains("delete", StringComparison.OrdinalIgnoreCase))
            .Select(change => change.Path("item").Path("path").AsText(string.Empty))
            .Where(IsContract)];

    private PullRequestContract? Contract(AzureDevOpsRepository repository, string path, string head) =>
        ContractOf(path, api.Get(ItemPath(repository, path, head)));

    private async Task<PullRequestContract?> ContractAsync(AzureDevOpsRepository repository, string path, string head, CancellationToken cancellation) =>
        ContractOf(path, await api.GetAsync(ItemPath(repository, path, head), cancellation).ConfigureAwait(false));

    private static string ItemPath(AzureDevOpsRepository repository, string path, string head) =>
        repository.Path() + "/items?path=" + Uri.EscapeDataString(path)
        + "&versionDescriptor.versionType=commit&versionDescriptor.version=" + Uri.EscapeDataString(head) + "&includeContent=true";

    private static PullRequestContract? ContractOf(string path, AzureDevOpsAnswer file)
    {
        if (file.Is(404))
        {
            return null;
        }
        var content = file.SucceededBody().Path("content");
        return content.IsTextual ? new PullRequestContract(path.TrimStart('/'), content.AsText()) : null;
    }

    private static PullRequestOutcome? Outcome(AzureDevOpsAnswer answer)
    {
        if (answer.Is(404))
        {
            return null;
        }
        var pullRequest = answer.SucceededBody();
        return pullRequest.Path("status").AsText() switch
        {
            "active" => new PullRequestOutcome(PullRequestState.Open, null),
            "completed" when DateTimeOffset.TryParse(pullRequest.Path("closedDate").AsText(), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var merged) => new PullRequestOutcome(PullRequestState.Merged, merged),
            "abandoned" => new PullRequestOutcome(PullRequestState.Closed, null),
            _ => null,
        };
    }

    private static bool IsContract(string file) => ContractExtensions.Any(extension => file.EndsWith(extension, StringComparison.OrdinalIgnoreCase));

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);
}
