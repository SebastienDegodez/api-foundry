using System.Text;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// Reads a contract file on a branch of a GitHub repository, as the GitHub App, with a token that may only read contents
/// (E1.1): the Anti-Corruption Layer that turns GitHub's file content
/// (<c>GET /repos/{owner}/{repo}/contents/{path}?ref={branch}</c>, base64) into a source-neutral
/// <see cref="ContractDocument"/> named by its path. A repository of another forge, a repository the App is not installed
/// on, or a branch without that file, gives none. GitHub not answering in time, or answering an error, is
/// <see cref="RepositoryUnavailableException"/>.
/// </summary>
internal sealed class GitHubContracts(GitHubApp app) : IRepositoryContractsGateway, IRepositoryContractFilesGateway
{
    /// <summary>The most tree entries read from one answer: more are reported as truncated.</summary>
    public const int MaximumEntries = 10_000;

    public ContractDocument? ContractAt(ContractLocation location)
    {
        try
        {
            if (location.Branch.Repository.Forge != Forge.GitHub || app.InstallationOn(location.Branch.Repository) is not { } installation)
            {
                return null;
            }
            return Read(location, app.TokenFor(installation, location.Branch.Repository, GitHubApp.ReadContents));
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new RepositoryUnavailableException(Forge.GitHub, unreachable);
        }
    }

    /// <summary>
    /// The files of the branch, as the App reads them with a token that may only read contents: the paths of the
    /// <c>blob</c> entries of <c>GET /repos/{owner}/{repo}/git/trees/{branch}?recursive=1</c> (E5.6), at most
    /// <see cref="MaximumEntries"/> entries read. GitHub's <c>truncated</c> flag, or reaching that bound, is reported rather
    /// than hidden. A repository the App is not installed on, or a branch GitHub does not know, gives none.
    /// </summary>
    public RepositoryFiles? FilesOn(RepositoryBranch branch)
    {
        try
        {
            if (branch.Repository.Forge != Forge.GitHub || app.InstallationOn(branch.Repository) is not { } installation)
            {
                return null;
            }
            return Tree(branch, app.TokenFor(installation, branch.Repository, GitHubApp.ReadContents));
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new RepositoryUnavailableException(Forge.GitHub, unreachable);
        }
    }

    /// <summary>The asynchronous form of <see cref="ContractAt"/>: the same contract, read without blocking.</summary>
    public async ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken)
    {
        try
        {
            if (location.Branch.Repository.Forge != Forge.GitHub
                || await app.InstallationOnAsync(location.Branch.Repository, cancellationToken).ConfigureAwait(false) is not { } installation)
            {
                return null;
            }
            var token = await app.TokenForAsync(installation, location.Branch.Repository, GitHubApp.ReadContents, cancellationToken).ConfigureAwait(false);
            return ContractOf(location, await app.Api.GetAsync(ContentsPath(location), token.Value, cancellationToken).ConfigureAwait(false));
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new RepositoryUnavailableException(Forge.GitHub, unreachable);
        }
    }

    /// <summary>The asynchronous form of <see cref="FilesOn"/>: the same files, read without blocking.</summary>
    public async ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken)
    {
        try
        {
            if (branch.Repository.Forge != Forge.GitHub
                || await app.InstallationOnAsync(branch.Repository, cancellationToken).ConfigureAwait(false) is not { } installation)
            {
                return null;
            }
            var token = await app.TokenForAsync(installation, branch.Repository, GitHubApp.ReadContents, cancellationToken).ConfigureAwait(false);
            return FilesOf(branch, await app.Api.GetAsync(TreePath(branch), token.Value, cancellationToken).ConfigureAwait(false));
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new RepositoryUnavailableException(Forge.GitHub, unreachable);
        }
    }

    private RepositoryFiles? Tree(RepositoryBranch branch, InstallationToken token) =>
        FilesOf(branch, app.Api.Get(TreePath(branch), token.Value));

    private static string TreePath(RepositoryBranch branch) =>
        "/repos/" + branch.Repository.Value + "/git/trees/" + Uri.EscapeDataString(branch.Branch.Value) + "?recursive=1";

    private static RepositoryFiles? FilesOf(RepositoryBranch branch, GitHubAnswer answer)
    {
        if (answer.Is(404))
        {
            return null;
        }
        var tree = GitHubApp.Succeeded(answer);
        var entries = tree.Path("tree");
        var truncated = tree.Path("truncated").AsBoolean(false) || entries.Count > MaximumEntries;
        return new RepositoryFiles(
            [.. entries.Elements().Take(MaximumEntries)
                .Where(entry => entry.Path("type").AsText() == "blob")
                .Select(entry => entry.Path("path").AsText())],
            truncated);
    }

    private ContractDocument? Read(ContractLocation location, InstallationToken token) =>
        ContractOf(location, app.Api.Get(ContentsPath(location), token.Value));

    private static string ContentsPath(ContractLocation location) =>
        "/repos/" + location.Branch.Repository.Value + "/contents/" + location.Path.Value + "?ref=" + Uri.EscapeDataString(location.Branch.Branch.Value);

    private static ContractDocument? ContractOf(ContractLocation location, GitHubAnswer file)
    {
        if (file.Is(404))
        {
            return null;
        }
        var content = GitHubApp.Succeeded(file);
        return IsBase64File(content) ? new ContractDocument(location.Path.Value, Decoded(content)) : null;
    }

    private static bool IsBase64File(JsonTree content) =>
        content.Path("type").AsText() == "file" && content.Path("encoding").AsText() == "base64";

    private static string Decoded(JsonTree content) => Encoding.UTF8.GetString(Convert.FromBase64String(content.Path("content").AsText()));
}
