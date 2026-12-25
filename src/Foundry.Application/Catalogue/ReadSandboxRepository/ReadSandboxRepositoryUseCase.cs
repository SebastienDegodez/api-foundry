using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadSandboxRepositoryQuery"/> (FR-604), for an administrator alone: the repository in force, and how its
/// workflow stands on the forge at this very reading. A forge that does not answer, or no longer lets Foundry read, does not
/// hide the declaration; one that can no longer be read is told, so that the administrator declares the repository again.
/// </summary>
public sealed class ReadSandboxRepositoryUseCase(IUserAuthorization authorization, IPartnerMockPublicationSources sources, ISandboxRepositoryStateGateway forge, TimeProvider clock)
{
    public async Task<SandboxRepositoryViewModel> HandleAsync(ReadSandboxRepositoryQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        try
        {
            return new SandboxRepositoryViewModel(await sources.CurrentAsync(cancellationToken) is { } declared ? await StandingAsync(declared, cancellationToken) : null);
        }
        catch (InvalidDataException)
        {
            return new SandboxRepositoryViewModel(null, true);
        }
    }

    private async Task<DeclaredSandboxViewModel> StandingAsync(SandboxRepository declared, CancellationToken cancellationToken)
    {
        var standing = new DeclaredSandboxViewModel(
            declared.Name.Forge.Identifier, declared.Name.Value, declared.Trace.By.Name, declared.Trace.At, SandboxWorkflowStanding.Unread);
        try
        {
            var workflow = sources.Workflow();
            var read = await forge.ReadAsync(declared.Name, workflow.Branch(), cancellationToken);
            var inPlace = read.Files.Holds(workflow.Files.Select(file => file.File()));
            return standing with
            {
                Workflow = StandingOf(inPlace, read.HasWorkflow),
                WorkflowPullRequest = inPlace ? null : read.WorkflowPullRequest,
                MocksPullRequests = [.. read.Mocks.Select(proposal => new MocksPullRequestViewModel(proposal.Number, proposal.Address, proposal.AwaitsAPerson(clock.GetUtcNow())))],
            };
        }
        catch (Exception unread) when (unread is SandboxForgeUnavailableException or SandboxRepositoryNotReachableException or SandboxRightMissingException or SandboxForgeNotServedException)
        {
            return standing;
        }
    }

    private static SandboxWorkflowStanding StandingOf(bool inPlace, bool hasWorkflow) => (inPlace, hasWorkflow) switch
    {
        (true, _) => SandboxWorkflowStanding.InPlace,
        (_, true) => SandboxWorkflowStanding.ToUpdate,
        _ => SandboxWorkflowStanding.ToMerge,
    };
}
