using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="DeclareSandboxRepositoryCommand"/> (FR-604): an administrator alone declares the repository, which the
/// platform created. Foundry must be able to write there, else every right that is missing is named; and the repository must
/// hold nothing but what a new one does and what Foundry writes, since Foundry removes from it what is no mock. Nothing is
/// recorded on a refusal, nor when the repository is already the one in force. A last declaration that can no longer be read is
/// put right by this one. The next pass proposes the workflow.
/// </summary>
public sealed class DeclareSandboxRepositoryUseCase(
    IUserAuthorization authorization, ISandboxRepositoryJournalGateway journal, ISandboxRepositoryForgeGateway forge, TimeProvider clock)
{
    private static readonly BranchName Nothing = new("foundry/workflow");

    public async Task HandleAsync(DeclareSandboxRepositoryCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var (id, repository, by) = command;
        await forge.RequireRightsAsync(repository, cancellationToken);
        var read = await forge.ReadAsync(repository, Nothing, cancellationToken);
        if (read.Files.Foreign() is { Count: > 0 } foreign)
        {
            throw new SandboxRepositoryNotDedicatedException(foreign);
        }

        if (await IsInForceAsync(repository, cancellationToken))
        {
            return;
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(id, new SandboxRepository(repository, new PartnerDecisionTrace(by, clock.GetUtcNow())), budget.Token);
    }

    private async Task<bool> IsInForceAsync(RepositoryName repository, CancellationToken cancellationToken)
    {
        try
        {
            return (await journal.CurrentAsync(cancellationToken))?.Name.IsThatOf(repository) == true;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }
}
