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

    private static readonly string[] ContractExtensions = [".yaml", ".yml", ".json"];

    public IReadOnlyList<OpenPullRequest> OpenOn(RepositoryName repository) =>
        Read<IReadOnlyList<OpenPullRequest>>(repository, [], Open);

    public IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest) =>
        Read<IReadOnlyList<PullRequestContract>>(repository, [], azure => Contracts(azure, pullRequest));

    public PullRequestOutcome? OutcomeOf(RepositoryName repository, int number) =>
        Read(repository, null, azure => Outcome(api.Get(azure.Path() + "/pullrequests/" + Number(number))));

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

    private IReadOnlyList<OpenPullRequest> Open(AzureDevOpsRepository repository)
    {
        var found = api.Get(repository.Path());
        if (found.Is(404))
        {
            return [];
        }
        var web = found.SucceededBody().Path("webUrl").AsText(string.Empty);
        return [.. api.Get(repository.Path() + "/pullrequests?searchCriteria.status=active&$top=" + Number(PageSize)).SucceededBody().Path("value").Elements()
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
        var pullRequestPath = repository.Path() + "/pullrequests/" + Number(pullRequest.Number);
        var iterations = api.Get(pullRequestPath + "/iterations").SucceededBody().Path("value").Elements()
            .Select(iteration => iteration.Path("id").AsLong(0)).ToList();
        if (iterations.Count == 0)
        {
            return [];
        }
        var changes = api.Get(pullRequestPath + "/iterations/" + iterations.Max().ToString(CultureInfo.InvariantCulture) + "/changes?$top=" + Number(PageSize));
        return [.. changes.SucceededBody().Path("changeEntries").Elements()
            .Take(PageSize)
            .Where(change => !change.Path("changeType").AsText(string.Empty).Contains("delete", StringComparison.OrdinalIgnoreCase))
            .Select(change => change.Path("item").Path("path").AsText(string.Empty))
            .Where(IsContract)
            .Select(path => Contract(repository, path, pullRequest.Head))
            .OfType<PullRequestContract>()];
    }

    private PullRequestContract? Contract(AzureDevOpsRepository repository, string path, string head)
    {
        var file = api.Get(repository.Path() + "/items?path=" + Uri.EscapeDataString(path)
            + "&versionDescriptor.versionType=commit&versionDescriptor.version=" + Uri.EscapeDataString(head) + "&includeContent=true");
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
