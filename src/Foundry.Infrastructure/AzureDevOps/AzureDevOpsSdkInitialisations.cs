using System.Text.Json.Nodes;
using Foundry.Domain.ClientGeneration;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// The initialisation of an SDK repository on Azure DevOps, as Foundry's identity (EP-007). It reads a file of the default branch
/// (<c>GET …/items?path=…&amp;includeContent=true</c>; none when Azure DevOps answers 404, a repository without a commit included)
/// and, when it holds none, the pull request active from a branch (<c>GET …/pullrequests</c>); apart, the pull
/// request active from the branch of the regeneration, with the same file read on that branch; nothing of a repository its
/// identity does not see or read. It writes in an order that never leaves a pull request open without its check: the first
/// commit of a repository that has none (a README of one line on its default branch, which the pull request rewrites); the
/// branch of the initialisation at the head of the default branch, moved back there when it is left from an earlier try or from a
/// pull request closed without a merge; one push of one commit of every file, titled as the pull request; the pipeline of
/// <c>azure-pipelines.yml</c>, found or created, then run on the branch (<see cref="AzureDevOpsSdkPipelines"/>), and the one that
/// regenerates the client, found or created without a run; the pull request last. A write is never made twice: whatever fails before the pull request, the repository is still to initialise, and asking
/// again starts from the branch. A branch already open in a pull request, which another click opened meanwhile, stops the writes;
/// one that changes while it is written, most often by another click, is <see cref="SdkInitialisationOvertakenException"/>.
/// A write Azure DevOps forbids is <see cref="SdkRepositoryRightMissingException"/>, naming the right it needs; any other answer,
/// or none, <see cref="SdkRepositoryForgeUnavailableException"/>.
/// </summary>
internal sealed class AzureDevOpsSdkInitialisations(AzureDevOpsApi api) : ISdkRepositoryForge
{
    public Task<SdkRepositoryReading?> ReadAsync(RepositoryName repository, string manifest, BranchName branch, CancellationToken cancellationToken) =>
        ReadAsync(repository, async found =>
            await FileAsync(found, manifest, found.DefaultBranch, cancellationToken).ConfigureAwait(false) is { } text
                ? new SdkRepositoryReading(text, null)
                : new SdkRepositoryReading(null, await OpenFromAsync(api, found, branch, cancellationToken).ConfigureAwait(false)),
            cancellationToken);

    public Task<SdkRegenerationReading?> RegenerationAsync(RepositoryName repository, string manifest, BranchName branch, CancellationToken cancellationToken) =>
        ReadAsync(repository, async found =>
            await OpenFromAsync(api, found, branch, cancellationToken).ConfigureAwait(false) is { } open
                ? new SdkRegenerationReading(open, await FileAsync(found, manifest, AzureDevOpsSdkRepository.Heads + branch.Value, cancellationToken).ConfigureAwait(false))
                : null,
            cancellationToken);

    public Task OpenAsync(RepositoryName repository, SdkPullRequest pullRequest, CancellationToken cancellationToken) =>
        AzureDevOpsSdkRepository.AnsweredAsync(async () =>
        {
            var found = await AzureDevOpsSdkRepository.FindAsync(api, repository, cancellationToken).ConfigureAwait(false)
                ?? throw new SdkRepositoryNotReachableException(repository);
            await new Writing(api, repository, found, pullRequest).OpenAsync(new AzureDevOpsSdkPipelines(api, repository, found), cancellationToken).ConfigureAwait(false);
            return true;
        });

    /// <summary>A read of a repository its identity sees and may read; none otherwise.</summary>
    private Task<T?> ReadAsync<T>(RepositoryName repository, Func<AzureDevOpsSdkRepository, Task<T?>> read, CancellationToken cancellation)
        where T : class =>
        AzureDevOpsSdkRepository.AnsweredAsync(async () =>
        {
            try
            {
                return await AzureDevOpsSdkRepository.FindAsync(api, repository, cancellation).ConfigureAwait(false) is { } found
                    ? await read(found).ConfigureAwait(false)
                    : null;
            }
            catch (Exception refused) when (refused is SdkRepositoryRightMissingException or SdkForgeTokenRefusedException)
            {
                return null;
            }
        });

    /// <summary>The text of a file at the head of this branch, <c>refs/heads/main</c>; none when Azure DevOps answers 404.</summary>
    private async Task<string?> FileAsync(AzureDevOpsSdkRepository repository, string path, string branch, CancellationToken cancellation)
    {
        var item = await api.GetAsync(repository.Path + "/items?path=" + Uri.EscapeDataString("/" + path) + "&versionDescriptor.versionType=branch&versionDescriptor.version="
            + Uri.EscapeDataString(branch[AzureDevOpsSdkRepository.Heads.Length..]) + "&includeContent=true", cancellation).ConfigureAwait(false);
        return item.Is(404) ? null : AzureDevOpsSdkRepository.Granted(item, AzureDevOpsRight.ReadCode).Path("content").AsText();
    }

    /// <summary>
    /// The address of the pull request active from this branch of this repository, never from a branch of the same name in a fork; none.
    /// Several may be, one for each target: the one to the default branch, as the pipeline of the regeneration takes it.
    /// </summary>
    private static async Task<Uri?> OpenFromAsync(AzureDevOpsApi api, AzureDevOpsSdkRepository repository, BranchName branch, CancellationToken cancellation)
    {
        var listed = await api.GetAsync(repository.Path + "/pullrequests?searchCriteria.sourceRefName=" + Uri.EscapeDataString(AzureDevOpsSdkRepository.Heads + branch.Value)
            + "&searchCriteria.sourceRepositoryId=" + repository.Id + "&searchCriteria.status=active", cancellation).ConfigureAwait(false);
        return AzureDevOpsSdkRepository.Granted(listed, AzureDevOpsRight.ReadCode).Path("value").Elements()
            .OrderByDescending(active => active.Path("targetRefName").AsText(string.Empty) == repository.DefaultBranch)
            .Select(active => new Uri(repository.Web + "/pullrequest/" + active.Path("pullRequestId").AsText()))
            .FirstOrDefault();
    }

    /// <summary>The writes of one initialisation, in order, on one repository.</summary>
    private sealed record Writing(AzureDevOpsApi Api, RepositoryName Asked, AzureDevOpsSdkRepository Repository, SdkPullRequest PullRequest)
    {
        private const string NoCommit = "0000000000000000000000000000000000000000";

        /// <summary>A pull request is active from that branch already.</summary>
        private const string AlreadyActive = "TF401179";

        /// <summary>The branch is no longer at the commit the push starts from.</summary>
        private const string AlreadyUpdated = "TF401028";

        /// <summary>What Azure DevOps answers of a branch Foundry's identity may not create or move.</summary>
        private static readonly string[] NotAllowed = ["createBranchPermissionRequired", "writePermissionRequired", "forcePushRequired"];

        private string Branch => AzureDevOpsSdkRepository.Heads + PullRequest.Branch.Value;

        public async Task OpenAsync(AzureDevOpsSdkPipelines pipelines, CancellationToken cancellation)
        {
            var left = await HeadAsync(Branch, cancellation).ConfigureAwait(false);
            if (left is not null && await OpenFromAsync(Api, Repository, PullRequest.Branch, cancellation).ConfigureAwait(false) is not null)
            {
                return;
            }

            var main = await HeadAsync(Repository.DefaultBranch, cancellation).ConfigureAwait(false) ?? await FirstCommitAsync(cancellation).ConfigureAwait(false);
            if (left != main)
            {
                Moved(await Api.PostAsync(Repository.Path + "/refs",
                    new JsonArray(new JsonObject { ["name"] = Branch, ["oldObjectId"] = left ?? NoCommit, ["newObjectId"] = main }), cancellation).ConfigureAwait(false));
            }

            var held = await HeldAtAsync(main, cancellation).ConfigureAwait(false);
            await PushAsync(Branch, main, [.. PullRequest.Files.Select(file => Change(file, held.Contains("/" + file.Path)))], cancellation).ConfigureAwait(false);
            var run = await pipelines.RunAsync(SdkPipelineFile.Checks, Branch, new Dictionary<string, string>(), cancellation).ConfigureAwait(false);
            // Created, not run: its nightly check starts by itself once its file is merged, even if every start of Foundry is lost.
            await pipelines.RequireAsync(SdkPipelineFile.Regeneration, cancellation).ConfigureAwait(false);
            var opened = await Api.PostAsync(Repository.Path + "/pullrequests", new JsonObject
            {
                ["sourceRefName"] = Branch,
                ["targetRefName"] = Repository.DefaultBranch,
                ["title"] = PullRequest.Title,
                ["description"] = PullRequest.Body + PullRequest.OfRun(run),
            }, cancellation).ConfigureAwait(false);
            if (!opened.RefusedWith(AlreadyActive))
            {
                AzureDevOpsSdkRepository.Granted(opened, AzureDevOpsRight.ContributeToPullRequests);
            }
        }

        /// <summary>
        /// The commit at the head of this branch; none when the repository has no such branch. Azure DevOps lists the branches
        /// whose name starts with the filter: only the one of exactly this name counts.
        /// </summary>
        private async Task<string?> HeadAsync(string branch, CancellationToken cancellation) =>
            AzureDevOpsSdkRepository.Granted(await Api.GetAsync(Repository.Path + "/refs?filter=" + Uri.EscapeDataString(branch["refs/".Length..]), cancellation).ConfigureAwait(false),
                    AzureDevOpsRight.ReadCode).Path("value").Elements()
                .Where(found => found.Path("name").AsText() == branch).Select(found => found.Path("objectId").AsText()).FirstOrDefault();

        /// <summary>The first commit of a repository that has none, on its default branch: a README of one line.</summary>
        private Task<string> FirstCommitAsync(CancellationToken cancellation) =>
            PushAsync(Repository.DefaultBranch, NoCommit, [Change(new SdkFile("README.md", "# " + Repository.Named.Name + "\n"), held: false)], cancellation);

        /// <summary>The paths of the files this commit holds, <c>/README.md</c>.</summary>
        private async Task<HashSet<string>> HeldAtAsync(string commit, CancellationToken cancellation) =>
            AzureDevOpsSdkRepository.Granted(await Api.GetAsync(Repository.Path + "/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=commit&versionDescriptor.version="
                    + commit, cancellation).ConfigureAwait(false), AzureDevOpsRight.ReadCode).Path("value").Elements()
                .Select(item => item.Path("path").AsText()).ToHashSet(StringComparer.Ordinal);

        /// <summary>One commit of these changes on a branch, from the commit it is at; the commit pushed.</summary>
        private async Task<string> PushAsync(string branch, string from, JsonObject[] changes, CancellationToken cancellation)
        {
            var pushed = await Api.PostAsync(Repository.Path + "/pushes", new JsonObject
            {
                ["refUpdates"] = new JsonArray(new JsonObject { ["name"] = branch, ["oldObjectId"] = from }),
                ["commits"] = new JsonArray(new JsonObject { ["comment"] = PullRequest.Title, ["changes"] = new JsonArray(changes) }),
            }, cancellation).ConfigureAwait(false);
            return pushed.RefusedWith(AlreadyUpdated)
                ? throw new SdkInitialisationOvertakenException(Asked)
                : AzureDevOpsSdkRepository.Granted(pushed, AzureDevOpsRight.WriteCode).Path("commits").Path(0).Path("commitId").AsText();
        }

        private static JsonObject Change(SdkFile file, bool held) => new JsonObject
        {
            ["changeType"] = held ? "edit" : "add",
            ["item"] = new JsonObject { ["path"] = "/" + file.Path },
            ["newContent"] = new JsonObject { ["content"] = file.Content, ["contentType"] = "rawtext" },
        };

        /// <summary>Azure DevOps answers 200 whatever becomes of a branch: its update says whether it was made.</summary>
        private void Moved(AzureDevOpsAnswer answer)
        {
            var update = AzureDevOpsSdkRepository.Granted(answer, AzureDevOpsRight.WriteCode).Path("value").Path(0);
            if (NotAllowed.Contains(update.Path("updateStatus").AsText()))
            {
                throw new SdkRepositoryRightMissingException([AzureDevOpsRight.WriteCode]);
            }

            if (!update.Path("success").AsBoolean(false))
            {
                throw new SdkInitialisationOvertakenException(Asked);
            }
        }
    }
}
