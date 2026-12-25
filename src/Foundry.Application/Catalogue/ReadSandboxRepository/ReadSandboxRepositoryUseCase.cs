using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadSandboxRepositoryQuery"/> (FR-604), for an administrator alone: the repository in force, and how its
/// workflow stands on the forge at this very reading. A forge that does not answer, or no longer lets Foundry read, does not
/// hide the declaration.
/// </summary>
public sealed class ReadSandboxRepositoryUseCase(IUserAuthorization authorization, IPartnerMockPublicationSources sources, ISandboxRepositoryStateGateway forge)
{
    public async Task<SandboxRepositoryViewModel> HandleAsync(ReadSandboxRepositoryQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        return new SandboxRepositoryViewModel(await sources.CurrentAsync(cancellationToken) is { } declared ? await StandingAsync(declared, cancellationToken) : null);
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
                Workflow = inPlace ? SandboxWorkflowStanding.InPlace : read.HasWorkflow ? SandboxWorkflowStanding.ToUpdate : SandboxWorkflowStanding.ToMerge,
                WorkflowPullRequest = inPlace ? null : read.WorkflowPullRequest,
                MocksPullRequest = read.Mocks?.Address,
            };
        }
        catch (Exception unread) when (unread is SandboxForgeUnavailableException or SandboxRepositoryNotReachableException or SandboxRightMissingException or SandboxForgeNotServedException)
        {
            return standing;
        }
    }
}
