using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="FollowSdkContractsCommand"/> (EP-007 AC-01, AC-03): for each SDK repository given to Foundry, the version of
/// its API now in force, never one only proposed (Q4), when it is not the last one imported (<c>SdkContractImports.ShouldImport</c>):
/// its text is found in git, journaled with its repository and its commit, then told (<see cref="SdkContractImported"/>). It is
/// journaled first, so that a version is told once, whatever becomes of what it starts: the scheduled check of the SDK
/// repository catches the rest up. An API whose contract comes from no bound repository is left. A forge that does not answer
/// for one API keeps nothing of it, so that the next pass tries again, and does not stop the others: the failures are thrown at
/// the end, together.
/// </summary>
public sealed class FollowSdkContractsUseCase(
    ISdkRepositoriesGateway repositories,
    ISdkContractsInForce contracts,
    ISdkContractOriginsGateway origins,
    ISdkContractImportJournalGateway journal,
    IDomainEventPublisher events)
{
    public async Task HandleAsync(FollowSdkContractsCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var imports = await journal.ReadAsync(cancellationToken);
        var failures = new List<Exception>();
        foreach (var target in (await repositories.ReadAsync(cancellationToken)).All.Select(repository => repository.Target))
        {
            try
            {
                await FollowAsync(command.Pass, target, imports, cancellationToken);
            }
            catch (Exception unread) when (unread is SdkRepositoryForgeUnavailableException or SdkContractUnreadableException)
            {
                failures.Add(unread);
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(failures);
        }
    }

    private async Task FollowAsync(PassId pass, SdkTarget target, SdkContractImports imports, CancellationToken cancellationToken)
    {
        if (await contracts.VersionOfAsync(target.Api, cancellationToken) is not { } version
            || !imports.ShouldImport(target, version)
            || await origins.OriginOfAsync(new ApiIdentity(target.Api, version), cancellationToken) is not { } origin)
        {
            return;
        }

        var imported = new SdkContractImported(target, new ContractRevision(version, origin));
        await journal.RecordAsync(new SdkContractImportId(pass, target), imported, cancellationToken);
        await events.PublishAsync(imported, cancellationToken);
    }
}
