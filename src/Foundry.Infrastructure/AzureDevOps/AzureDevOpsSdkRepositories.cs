using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// An SDK repository on Azure DevOps, as Foundry's identity reads it (EP-007), with its PAT or its Entra token. Its name is asked
/// first, and refused on an Azure DevOps Server, whose pipelines have no agent hosted by Microsoft. Its rights are
/// those Azure DevOps evaluates for the identity that asks (<c>POST /{organization}/_apis/security/permissionevaluationbatch</c>):
/// on the repository, « Read », « Contribute » with « Create branch », and « Contribute to pull requests »; on the project,
/// « Create build pipeline » and « Queue builds », whose bits the namespace of the builds names
/// (<c>GET /{organization}/_apis/securitynamespaces/{namespace}</c>). A token that may not ask is refused, naming that right: the
/// others are then unknown. The evaluation says nothing of the scopes of a PAT: a scope that lacks shows on the exchange it
/// covers, refused with the right it needs. The root is the first level of the default branch (<c>GET …/items</c>); a repository
/// without a commit (404) holds nothing. Never creates a repository. Any other answer is
/// <see cref="SdkRepositoryForgeUnavailableException"/>.
/// </summary>
internal sealed class AzureDevOpsSdkRepositories(AzureDevOpsApi api) : ISdkRepositoryForgesGateway
{
    private const string GitRepositories = "2e9eb7ed-3c0a-47d4-87c1-0ffdd275fd87";
    private const string Builds = "33344d9c-fc72-4d6f-aba5-fa317101a7e9";

    /// <summary>« Create build pipeline », under the two names Microsoft documents for it.</summary>
    private static readonly string[] CreatePipeline = ["CreateBuildDefinition", "CreateBuildPipeline"];

    private static readonly string[] QueueBuilds = ["QueueBuilds"];

    public Task<RepositoryName?> NameOfAsync(RepositoryName repository, CancellationToken cancellationToken) => api.InTheCloud
        ? AzureDevOpsSdkRepository.AnsweredAsync(async () =>
            await AzureDevOpsSdkRepository.FindAsync(api, repository, cancellationToken).ConfigureAwait(false) is { } found
                ? new RepositoryName(Forge.AzureDevOps, found.Named.Named())
                : null)
        : throw new SdkRepositoryForgeNotServedException(Forge.AzureDevOps, " Server");

    public Task<ForgeRights?> RightsOnAsync(RepositoryName repository, CancellationToken cancellationToken) => AzureDevOpsSdkRepository.AnsweredAsync(async () =>
    {
        if (await AzureDevOpsSdkRepository.FindAsync(api, repository, cancellationToken).ConfigureAwait(false) is not { } found)
        {
            return null;
        }

        var actions = AzureDevOpsSdkRepository.Granted(
                await api.GetAsync(found.Named.SecurityNamespace(Builds), cancellationToken).ConfigureAwait(false), AzureDevOpsRight.ReadRights)
            .Path("value").Path(0).Path("actions");
        var git = "repoV2/" + found.Project + "/" + found.Id;
        (string Right, string Namespace, string Token, int Bit)[] asked =
        [
            (AzureDevOpsRight.ReadCode, GitRepositories, git, 2),
            (AzureDevOpsRight.WriteCode, GitRepositories, git, 4),
            (AzureDevOpsRight.WriteCode, GitRepositories, git, 16),
            (AzureDevOpsRight.ContributeToPullRequests, GitRepositories, git, 16384),
            (AzureDevOpsRight.CreatePipeline, Builds, found.Project, BitOf(actions, CreatePipeline)),
            (AzureDevOpsRight.RunBuild, Builds, found.Project, BitOf(actions, QueueBuilds)),
        ];
        var evaluated = AzureDevOpsSdkRepository.Granted(await api.PostAsync(found.Named.PermissionEvaluation(), new JsonObject
        {
            ["alwaysAllowAdministrators"] = false,
            ["evaluations"] = new JsonArray([.. asked.Select(right => new JsonObject
            {
                ["securityNamespaceId"] = right.Namespace,
                ["token"] = right.Token,
                ["permissions"] = right.Bit,
            })]),
        }, cancellationToken).ConfigureAwait(false), AzureDevOpsRight.ReadRights).Path("evaluations");
        var refused = asked.Where((_, index) => !evaluated.Path(index).Path("value").AsBoolean(false)).Select(right => right.Right);
        return ForgeRights.OnAzureDevOps(AzureDevOpsRight.SdkNeeds.Except(refused));
    });

    public Task<RepositoryRoot> RootOfAsync(RepositoryName repository, CancellationToken cancellationToken) => AzureDevOpsSdkRepository.AnsweredAsync(async () =>
    {
        var found = await AzureDevOpsSdkRepository.FindAsync(api, repository, cancellationToken).ConfigureAwait(false)
            ?? throw new SdkRepositoryNotReachableException(repository);
        var listed = await api.GetAsync(found.Path + "/items?scopePath=%2F&recursionLevel=OneLevel&versionDescriptor.versionType=branch&versionDescriptor.version="
            + Uri.EscapeDataString(found.DefaultBranch[AzureDevOpsSdkRepository.Heads.Length..]), cancellationToken).ConfigureAwait(false);
        return listed.Is(404)
            ? RepositoryRoot.Empty
            : new RepositoryRoot(AzureDevOpsSdkRepository.Granted(listed, AzureDevOpsRight.ReadCode).Path("value").Elements()
                .Select(entry => new RootEntry(entry.Path("path").AsText().TrimStart('/'), entry.Path("isFolder").AsBoolean(false)))
                .Where(entry => entry.Name.Length > 0));
    });

    /// <summary>The bit of the first of these actions the namespace names.</summary>
    private static int BitOf(JsonTree actions, string[] names) =>
        actions.Elements().Where(action => names.Contains(action.Path("name").AsText())).Select(action => (int?)action.Path("bit").AsLong(0)).FirstOrDefault()
        ?? throw new AzureDevOpsUnreachableException("Azure DevOps names no right " + names[0]);
}
