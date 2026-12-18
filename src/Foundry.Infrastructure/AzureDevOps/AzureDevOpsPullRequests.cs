using System.Globalization;
using System.Text.Json.Nodes;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// Opens a pull request on Azure DevOps with Foundry's token (E1.5): the Anti-Corruption Layer between a
/// <see cref="PullRequestDelivery"/> and the Azure DevOps REST API. A repository of another forge is not reached. A
/// description longer than Azure DevOps keeps (4,000 characters) is refused before anything is sent
/// (<see cref="PullRequestBodyTooLongException"/>): the reviewed text is never cut. Then the repository is found (its id,
/// its project's id and its web address); a token Azure DevOps refuses there (401, 403, or its sign-in page, 203) is the
/// missing right « Code (Read &amp; Write) ». Azure DevOps then evaluates, for Foundry's identity on it, the rights « Create
/// branch » and « Contribute to pull requests »: one missing is that right too, and nothing is written
/// (<see cref="ForgePermissionMissingException"/>); a token that may not ask (outside its scopes) leaves the question to the
/// writes themselves, each refused for the same right. Then the head of the base branch is read; for a team folder change,
/// the file at the base commit must be the one the change was computed from, else nothing is written
/// (<see cref="TeamFolderOutdatedException"/>); and the proposal's branch must not exist. The branch is created at the base
/// commit, only if no one holds that name (create only, never forced); one push then moves it from the base commit to one
/// commit of every file (added, or edited when the base holds it) whose message is the pull request title; then the pull
/// request with the frozen title and description. A push or a pull request Azure DevOps refuses has the branch Foundry
/// created deleted, from the commit Foundry left it at only: a branch moved by someone else is left, and a deletion Azure
/// DevOps refuses is logged, without the token. The pull request opened from a branch is read back
/// (<c>GET .../pullrequests?searchCriteria.sourceRefName=refs/heads/{branch}&amp;searchCriteria.status=all</c>, the most
/// recent first), at the repository's <c>webUrl</c> then <c>/pullrequest/{id}</c>: none on another forge, on a repository
/// Azure DevOps does not know, or when it lists none. A pull request active from the branch of a delivery is rewritten
/// (FR-302, Q2): found by its source branch (<c>searchCriteria.status=active</c>), none otherwise; one push moves the branch
/// from its head to one commit of every file (edited when that head holds it), then the pull request is given the title and
/// description of the delivery (<c>PATCH .../pullrequests/{id}</c>).
/// </summary>
internal sealed class AzureDevOpsPullRequests(AzureDevOpsApi api, IForgeLog log) : IForgePullRequests
{
    /// <summary>The longest description Azure DevOps keeps.</summary>
    public const int DescriptionLimit = 4_000;

    /// <summary>The right a token needs to push and open pull requests, as Azure DevOps names it.</summary>
    public const string CodeWrite = "Code (Read & Write)";

    /// <summary>The security namespace of Git repositories.</summary>
    private const string GitRepositories = "2e9eb7ed-3c0a-47d4-87c1-0ffdd275fd87";

    private const string NoCommit = "0000000000000000000000000000000000000000";
    private const string Heads = "refs/heads/";

    /// <summary>« Create branch », « Contribute to pull requests ».</summary>
    private static readonly int[] WriteRights = [16, 16384];

    /// <summary>
    /// The blob a base holds at a path where it holds no file: the empty text's, so that a file a team folder change
    /// creates (E4.2) is expected absent, and a file created there since is never overwritten.
    /// </summary>
    private static readonly string Absent = BlobId.Of(string.Empty).Value;

    /// <summary>A branch someone holds already: the creation found it there.</summary>
    private static readonly string[] Held = ["staleOldObjectId", "refNameConflict"];

    /// <summary>A branch Foundry's identity may not create.</summary>
    private static readonly string[] NotAllowed = ["createBranchPermissionRequired", "writePermissionRequired"];

    /// <summary>A branch the repository's policies refuse.</summary>
    private static readonly string[] RuledOut = ["rejectedByPolicy", "rejectedByPlugin", "locked"];

    /// <summary>
    /// A pull request Azure DevOps does not open for a reason of its own: an active one exists from that branch already,
    /// or the branch is gone.
    /// </summary>
    private static readonly string[] PullRequestRefusals = ["TF401179", "TF401398"];

    public async ValueTask<OpenedPullRequest> OpenAsync(PullRequestDelivery delivery, CancellationToken cancellationToken)
    {
        var repository = Checked(delivery);
        try
        {
            var target = TargetOf(repository, delivery, await api.GetAsync(repository.Path(), cancellationToken).ConfigureAwait(false));
            await target.CheckRightsAsync(api, cancellationToken).ConfigureAwait(false);
            return await new Writing(api, target, delivery, log).OpenAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (AzureDevOpsUnreachableException unreachable)
        {
            throw new ForgeUnavailableException(Forge.AzureDevOps, unreachable);
        }
    }

    public async ValueTask<Uri?> UpdateAsync(PullRequestDelivery delivery, CancellationToken cancellationToken)
    {
        var repository = Checked(delivery);
        try
        {
            var target = TargetOf(repository, delivery, await api.GetAsync(repository.Path(), cancellationToken).ConfigureAwait(false));
            return await new Writing(api, target, delivery, log).UpdateAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (AzureDevOpsUnreachableException unreachable)
        {
            throw new ForgeUnavailableException(Forge.AzureDevOps, unreachable);
        }
    }

    public async ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken)
    {
        if (AzureDevOpsRepository.Of(repository) is not { } azure)
        {
            return null;
        }
        try
        {
            var found = await api.GetAsync(azure.Path(), cancellationToken).ConfigureAwait(false);
            if (found.Is(404))
            {
                return null;
            }
            var body = found.SucceededBody();
            var listed = (await api.GetAsync(azure.Path(body.Path("id").AsText()) + "/pullrequests?searchCriteria.sourceRefName="
                + Uri.EscapeDataString(Heads + head.Value) + "&searchCriteria.status=all", cancellationToken).ConfigureAwait(false)).SucceededBody();
            return listed.Path("value").Elements()
                .Select(pullRequest => pullRequest.Path("pullRequestId").AsText(string.Empty))
                .Where(number => number.Length > 0)
                .Select(number => new Uri(body.Path("webUrl").AsText() + "/pullrequest/" + number, UriKind.RelativeOrAbsolute))
                .FirstOrDefault();
        }
        catch (AzureDevOpsUnreachableException unreachable)
        {
            throw new ForgeUnavailableException(Forge.AzureDevOps, unreachable);
        }
    }

    /// <summary>The repository of the delivery, refused before anything is sent when it is of another forge or the description is too long.</summary>
    private static AzureDevOpsRepository Checked(PullRequestDelivery delivery)
    {
        var repository = AzureDevOpsRepository.Of(delivery.Base().Repository) ?? throw new ForgeRepositoryNotFoundException(delivery.Base());
        return delivery.Description().Body.Value.Length > DescriptionLimit ? throw new PullRequestBodyTooLongException(DescriptionLimit) : repository;
    }

    private static Target TargetOf(AzureDevOpsRepository repository, PullRequestDelivery delivery, AzureDevOpsAnswer found)
    {
        if (found.Is(404))
        {
            throw new ForgeRepositoryNotFoundException(delivery.Base());
        }
        var body = RefusedWrite(found);
        return new Target(repository, body.Path("id").AsText(), body.Path("project").Path("id").AsText(), body.Path("webUrl").AsText());
    }

    /// <summary>
    /// The body of an accepted exchange; one where Azure DevOps refuses the token or its identity (401, 403, or its
    /// sign-in page) names the right it needs.
    /// </summary>
    private static JsonTree RefusedWrite(AzureDevOpsAnswer answer) =>
        answer.Forbidden() ? throw new ForgePermissionMissingException(CodeWrite) : answer.SucceededBody();

    /// <summary>The repository the pull request is opened in, as Azure DevOps knows it.</summary>
    private sealed record Target(AzureDevOpsRepository Repository, string Id, string Project, string Web)
    {
        public string Path() => Repository.Path(Id);

        /// <summary>
        /// Refuses, before any write, when Foundry's identity may not create the branch or contribute to the pull request.
        /// A token that may not ask (401, 403) leaves the question to the writes.
        /// </summary>
        public async Task CheckRightsAsync(AzureDevOpsApi api, CancellationToken cancellation) =>
            Verified(await api.PostAsync(Repository.PermissionEvaluation(), Evaluation(), cancellation).ConfigureAwait(false));

        private JsonObject Evaluation()
        {
            var evaluations = new JsonArray([.. WriteRights.Select(right => new JsonObject
            {
                ["securityNamespaceId"] = GitRepositories,
                ["token"] = "repoV2/" + Project + "/" + Id,
                ["permissions"] = right,
            })]);
            return new JsonObject { ["alwaysAllowAdministrators"] = false, ["evaluations"] = evaluations };
        }

        private static void Verified(AzureDevOpsAnswer evaluated)
        {
            if (evaluated.Forbidden())
            {
                return;
            }
            var values = evaluated.SucceededBody().Path("evaluations");
            var granted = values.Count == WriteRights.Length && values.Elements().All(value => value.Path("value").AsBoolean(false));
            if (!granted)
            {
                throw new ForgePermissionMissingException(CodeWrite);
            }
        }
    }

    /// <summary>The writes of one delivery, in order, on one repository.</summary>
    private sealed record Writing(AzureDevOpsApi Api, Target Target, PullRequestDelivery Delivery, IForgeLog Log)
    {
        public async Task<OpenedPullRequest> OpenAsync(CancellationToken cancellation)
        {
            var @base = BaseHead(await Api.GetAsync(HeadPath(Delivery.Base().Branch), cancellation).ConfigureAwait(false));
            foreach (var file in Delivery.Expected())
            {
                Expect(file, await Api.GetAsync(ItemPath("/" + file.Path, @base), cancellation).ConfigureAwait(false));
            }
            NotCreatedYet(await Api.GetAsync(HeadPath(Delivery.Branch()), cancellation).ConfigureAwait(false));
            var push = await PushAsync(@base, cancellation).ConfigureAwait(false);
            Created(await Api.PostAsync(Target.Path() + "/refs", Update(NoCommit, @base), cancellation).ConfigureAwait(false));
            var commit = await PushedAsync(push, @base, cancellation).ConfigureAwait(false);
            try
            {
                return Opened(await Api.PostAsync(Target.Path() + "/pullrequests", PullRequest(), cancellation).ConfigureAwait(false), commit);
            }
            catch (Exception)
            {
                await DeleteBranchAsync(commit, cancellation).ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>
        /// The pull request active from the branch of the delivery, rewritten: one push of its files from the head of the
        /// branch, then its title and description those of the delivery; none when none is active from that branch, or the
        /// branch is gone.
        /// </summary>
        public async Task<Uri?> UpdateAsync(CancellationToken cancellation)
        {
            var listed = RefusedWrite(await Api.GetAsync(Target.Path() + "/pullrequests?searchCriteria.sourceRefName=" + Uri.EscapeDataString(Heads + Delivery.Branch().Value)
                + "&searchCriteria.status=active", cancellation).ConfigureAwait(false));
            var number = listed.Path("value").Elements().Select(pullRequest => pullRequest.Path("pullRequestId").AsText(string.Empty)).FirstOrDefault(id => id.Length > 0);
            if (number is null || HeadOf(await Api.GetAsync(HeadPath(Delivery.Branch()), cancellation).ConfigureAwait(false), Delivery.Branch()) is not { } head)
            {
                return null;
            }

            PushedCommit(await Api.PostAsync(Target.Path() + "/pushes", await PushAsync(head, cancellation).ConfigureAwait(false), cancellation).ConfigureAwait(false));
            RefusedWrite(await Api.PatchAsync(Target.Path() + "/pullrequests/" + number, PullRequestText(), cancellation).ConfigureAwait(false));
            return new Uri(Target.Web + "/pullrequest/" + number, UriKind.RelativeOrAbsolute);
        }

        private OpenedPullRequest Opened(AzureDevOpsAnswer opened, string commit)
        {
            if (PullRequestRefusals.Any(opened.RefusedWith))
            {
                throw new PullRequestRefusedException(Forge.AzureDevOps, Delivery.Branch());
            }
            var number = RefusedWrite(opened).Path("pullRequestId").AsText();
            return new OpenedPullRequest(new Uri(Target.Web + "/pullrequest/" + number, UriKind.RelativeOrAbsolute), Delivery.Branch(), Pin(number, commit));
        }

        /// <summary>The id Azure DevOps gave the pull request and the commit Foundry pushed, when Azure DevOps named both (E4.3).</summary>
        private static PullRequestPin? Pin(string number, string commit) =>
            string.IsNullOrWhiteSpace(number) || string.IsNullOrWhiteSpace(commit) ? null : new PullRequestPin(number, new MergeCommit(commit));

        private string BaseHead(AzureDevOpsAnswer refs) => HeadOf(refs, Delivery.Base().Branch) ?? throw new ForgeRepositoryNotFoundException(Delivery.Base());

        private void NotCreatedYet(AzureDevOpsAnswer refs)
        {
            if (HeadOf(refs, Delivery.Branch()) is not null)
            {
                throw new PullRequestBranchExistsException(Delivery.Branch());
            }
        }

        private string HeadPath(BranchName branch) => Target.Path() + "/refs?filter=" + Uri.EscapeDataString("heads/" + branch.Value);

        /// <summary>
        /// The commit at the head of this branch; none when the repository has no such branch. Azure DevOps lists the
        /// branches whose name starts with the filter: only the one of exactly this name counts.
        /// </summary>
        private static string? HeadOf(AzureDevOpsAnswer answer, BranchName branch)
        {
            var name = Heads + branch.Value;
            var refs = RefusedWrite(answer).Path("value");
            return refs.Elements().Where(found => found.Path("name").AsText() == name).Select(found => found.Path("objectId").AsText()).FirstOrDefault();
        }

        private void Created(AzureDevOpsAnswer created)
        {
            if (created.Forbidden())
            {
                throw new ForgePermissionMissingException(CodeWrite);
            }
            var result = created.Body.Path("value").Path(0);
            if (created.Succeeded() && result.Path("success").AsBoolean(false))
            {
                return;
            }
            var status = result.Path("updateStatus").AsText(created.Status.ToString(CultureInfo.InvariantCulture));
            if (Held.Contains(status))
            {
                throw new PullRequestBranchExistsException(Delivery.Branch());
            }
            if (NotAllowed.Contains(status))
            {
                throw new ForgePermissionMissingException(CodeWrite);
            }
            if (RuledOut.Contains(status))
            {
                throw new ForgeRulesRefusedException(Delivery.Branch());
            }
            throw new AzureDevOpsUnreachableException("Azure DevOps did not create the branch: " + status);
        }

        private async Task<JsonObject> PushAsync(string @base, CancellationToken cancellation)
        {
            var changes = new List<JsonObject>();
            foreach (var file in Delivery.Files())
            {
                changes.Add(Change(file, HeldAt(await Api.GetAsync(ItemPath("/" + file.Path, @base), cancellation).ConfigureAwait(false))));
            }
            return PushBody(new JsonArray([.. changes]), @base);
        }

        private JsonObject PushBody(JsonArray changes, string @base) => new()
        {
            ["refUpdates"] = new JsonArray(new JsonObject { ["name"] = Heads + Delivery.Branch().Value, ["oldObjectId"] = @base }),
            ["commits"] = new JsonArray(new JsonObject { ["comment"] = Delivery.Description().Title.Value, ["changes"] = changes }),
        };

        private async Task<string> PushedAsync(JsonObject push, string @base, CancellationToken cancellation)
        {
            try
            {
                return PushedCommit(await Api.PostAsync(Target.Path() + "/pushes", push, cancellation).ConfigureAwait(false));
            }
            catch (Exception)
            {
                await DeleteBranchAsync(@base, cancellation).ConfigureAwait(false);
                throw;
            }
        }

        private string PushedCommit(AzureDevOpsAnswer pushed)
        {
            if (pushed.RefusedWith("TF401028"))
            {
                throw new PullRequestBranchExistsException(Delivery.Branch());
            }
            if (pushed.RefusedWith("TF402455"))
            {
                throw new ForgeRulesRefusedException(Delivery.Branch());
            }
            return RefusedWrite(pushed).Path("commits").Path(0).Path("commitId").AsText();
        }

        private static JsonObject Change(ProposedFile file, bool held) => new()
        {
            ["changeType"] = held ? "edit" : "add",
            ["item"] = new JsonObject { ["path"] = "/" + file.Path },
            ["newContent"] = new JsonObject { ["content"] = file.Content, ["contentType"] = "rawtext" },
        };

        /// <summary>
        /// Refuses, before any write, a base commit that does not hold this file with this content: the change was computed
        /// from a copy the base has moved away from.
        /// </summary>
        private void Expect(BaseFile file, AzureDevOpsAnswer item)
        {
            var held = item.Is(404) ? Absent : RefusedWrite(item).Path("objectId").AsText();
            if (file.Blob.Value != held)
            {
                throw new TeamFolderOutdatedException(Delivery.Base(), file.Path);
            }
        }

        private string ItemPath(string path, string @base) =>
            Target.Path() + "/items?path=" + Uri.EscapeDataString(path)
                + "&versionDescriptor.versionType=commit&versionDescriptor.version=" + @base;

        /// <summary>Whether the base commit holds this file already.</summary>
        private static bool HeldAt(AzureDevOpsAnswer item)
        {
            if (item.Is(404))
            {
                return false;
            }
            RefusedWrite(item);
            return true;
        }

        private async Task DeleteBranchAsync(string commit, CancellationToken cancellation)
        {
            string? status;
            try
            {
                status = NotDeleted(await Api.PostAsync(Target.Path() + "/refs", Update(commit, NoCommit), cancellation).ConfigureAwait(false));
            }
            catch (AzureDevOpsUnreachableException)
            {
                status = "unreachable";
            }
            Left(status);
        }

        /// <summary>Why Azure DevOps did not delete the branch; none when it did.</summary>
        private static string? NotDeleted(AzureDevOpsAnswer deleted)
        {
            var result = deleted.Body.Path("value").Path(0);
            return deleted.Succeeded() && result.Path("success").AsBoolean(false)
                ? null
                : result.Path("updateStatus").AsText(deleted.Status.ToString(CultureInfo.InvariantCulture));
        }

        private void Left(string? status)
        {
            if (status is not null)
            {
                Log.Warn("The branch " + Heads + Delivery.Branch().Value + " was left in " + Target.Repository.Named() + ": Azure DevOps did not delete it (" + status + ")");
            }
        }

        /// <summary>The update of the proposal's branch from one commit to another.</summary>
        private JsonArray Update(string from, string to) =>
            new(new JsonObject { ["name"] = Heads + Delivery.Branch().Value, ["oldObjectId"] = from, ["newObjectId"] = to });

        private JsonObject PullRequestText() => new()
        {
            ["title"] = Delivery.Description().Title.Value,
            ["description"] = Delivery.Description().Body.Value,
        };

        private JsonObject PullRequest() => new()
        {
            ["sourceRefName"] = Heads + Delivery.Branch().Value,
            ["targetRefName"] = Heads + Delivery.Base().Branch.Value,
            ["title"] = Delivery.Description().Title.Value,
            ["description"] = Delivery.Description().Body.Value,
        };
    }
}
