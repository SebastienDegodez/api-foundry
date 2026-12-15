using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.AzureDevOpsRepositories;

/// <summary>
/// In-memory delivery port of the Azure DevOps acceptance tests: it records each branch it pushes with its pull request.
/// A token without « Code (Read &amp; Write) » refuses before recording anything, as the Azure DevOps adapter has the
/// identity's rights evaluated before any push (proven against Azure DevOps simulated by Microcks by the entry point's
/// integration tests).
/// </summary>
internal sealed class InMemoryAzureDevOpsForge : IPullRequestForgeGateway
{
    private readonly List<Foundry.Domain.Proposal.PullRequestDelivery> pushed = [];
    private bool codeWritable = true;

    public void WithoutCodeWrite() => codeWritable = false;

    public IReadOnlyList<Foundry.Domain.Proposal.PullRequestDelivery> Pushed() => [.. pushed];

    public ValueTask<Uri?> AddressOfAsync(Foundry.Domain.SharedKernel.RepositoryName repository, Foundry.Domain.SharedKernel.BranchName head, CancellationToken cancellationToken) =>
        ValueTask.FromResult<Uri?>(null);

    public ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Open(delivery));

    public OpenedPullRequest Open(Foundry.Domain.Proposal.PullRequestDelivery delivery)
    {
        if (!codeWritable)
        {
            throw new ForgePermissionMissingException("Code (Read & Write)");
        }

        pushed.Add(delivery);
        return new OpenedPullRequest(new Uri("https://dev.azure.com/contoso/Payments/_git/order-api/pullrequest/" + pushed.Count), delivery.Branch());
    }
}
