using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// Reads a contract file on a branch of an Azure DevOps repository with Foundry's token (E1.1): the Anti-Corruption Layer
/// that turns the Git Items answer
/// (<c>GET /{organization}/{project}/_apis/git/repositories/{repository}/items?path=/{path}&amp;versionDescriptor.version={branch}&amp;includeContent=true</c>)
/// into a source-neutral <see cref="ContractDocument"/> named by its path. Reads only: the token needs no more than « Code
/// (Read) ». A repository of another forge, a project or repository the token does not reach, or a branch without that
/// file (404), gives none. Azure DevOps not answering in time, or answering an error, is
/// <see cref="RepositoryUnavailableException"/>.
/// <para>
/// It also lists the files of a branch (E5.6), as GitHub's tree does: the Git Items list
/// (<c>GET .../items?scopePath=/&amp;recursionLevel=Full&amp;versionDescriptor.version={branch}</c>), only its files
/// (blobs: no folder, no submodule), the leading <c>/</c> of each path removed, at most <see cref="MaximumEntries"/>
/// entries read (folders included); more entries mark the listing truncated.
/// </para>
/// </summary>
internal sealed class AzureDevOpsContracts(AzureDevOpsApi api) : IRepositoryContractsGateway, IRepositoryContractFilesGateway
{
    public const int MaximumEntries = 10_000;

    public ContractDocument? ContractAt(ContractLocation location)
    {
        try
        {
            return AzureDevOpsRepository.Of(location.Branch.Repository) is { } repository ? Read(repository, location) : null;
        }
        catch (AzureDevOpsUnreachableException unreachable)
        {
            throw new RepositoryUnavailableException(Forge.AzureDevOps, unreachable);
        }
    }

    public RepositoryFiles? FilesOn(RepositoryBranch branch)
    {
        try
        {
            return AzureDevOpsRepository.Of(branch.Repository) is { } repository ? List(repository, branch) : null;
        }
        catch (AzureDevOpsUnreachableException unreachable)
        {
            throw new RepositoryUnavailableException(Forge.AzureDevOps, unreachable);
        }
    }

    private ContractDocument? Read(AzureDevOpsRepository repository, ContractLocation location)
    {
        var file = api.Get(repository.Path() + "/items?path=" + AzureDevOpsApi.Encoded("/" + location.Path.Value)
            + "&versionDescriptor.versionType=branch&versionDescriptor.version="
            + AzureDevOpsApi.Encoded(location.Branch.Branch.Value) + "&includeContent=true");
        if (file.Is(404))
        {
            return null;
        }
        var content = file.SucceededBody().Path("content");
        return content.IsTextual ? new ContractDocument(location.Path.Value, content.AsText()) : null;
    }

    private RepositoryFiles? List(AzureDevOpsRepository repository, RepositoryBranch branch)
    {
        var listing = api.Get(repository.Path()
            + "/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version="
            + AzureDevOpsApi.Encoded(branch.Branch.Value));
        if (listing.Is(404))
        {
            return null;
        }
        var entries = listing.SucceededBody().Path("value");
        return new RepositoryFiles(
            [.. entries.Elements().Take(MaximumEntries)
                .Where(entry => entry.Path("gitObjectType").AsText() == "blob")
                .Select(entry => entry.Path("path").AsText())
                .Select(path => path.StartsWith('/') ? path[1..] : path)],
            entries.Count > MaximumEntries);
    }
}
