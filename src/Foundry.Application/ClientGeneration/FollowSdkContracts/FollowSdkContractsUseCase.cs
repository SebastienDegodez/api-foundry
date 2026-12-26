using Foundry.Application.Shared;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="FollowSdkContractsCommand"/> (EP-007 AC-01, AC-03): for each SDK repository given to Foundry whose CI regenerates it
/// (<c>SdkRepository.RegeneratesItself</c>), the version of
/// its API now in force, never one only proposed (Q4), when it is not the last one imported (<c>SdkContractImports.ShouldImport</c>):
/// its text is found in git, journaled with its repository, its commit and the identifier of the SDK repository, then told
/// (<see cref="SdkContractImported"/>), both within one <see cref="WriteBudget"/>, so that a stop of Foundry does not come between
/// them. It is journaled first, so that a version is told once, whatever becomes of what it starts: the scheduled check of the SDK
/// repository catches the rest up. An API whose contract comes from no bound repository is left. A repository that is no longer
/// the one of the first import (<c>SdkContractImports.Recognises</c>) is refused with <see cref="SdkRepositoryReplacedException"/>.
/// One whose pipeline was revoked (<see cref="SdkPipelineRevokedException"/>) is left: nothing is imported nor started for it.
/// A forge that does not answer for one API, or revocations nobody can read, keeps nothing of it, so that the next pass tries again, and does not stop the others:
/// the failures are thrown at the end, together.
/// </summary>
public sealed class FollowSdkContractsUseCase(
    ISdkRepositoriesGateway repositories,
    ISdkContractSources sources,
    ISdkContractImportJournalGateway journal,
    IDomainEventPublisher events)
{
    public async Task HandleAsync(FollowSdkContractsCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var imports = await journal.ReadAsync(cancellationToken);
        var failures = new List<Exception>();
        foreach (var repository in (await repositories.ReadAsync(cancellationToken)).InTurnFor(command.Pass).Where(given => given.RegeneratesItself))
        {
            try
            {
                await FollowAsync(command.Pass, repository, imports, cancellationToken);
            }
            catch (Exception unfollowed) when (unfollowed is SdkRepositoryForgeUnavailableException or SdkContractUnreadableException
                or SdkRepositoryNotReachableException or SdkRepositoryReplacedException or SdkPipelineRevocationsUnreadableException)
            {
                failures.Add(unfollowed);
            }
            catch (SdkPipelineRevokedException)
            {
                // Its CI would read nothing: the version is imported, and the CI started, once the pipeline is authorised again.
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(failures);
        }
    }

    private async Task FollowAsync(PassId pass, SdkRepository repository, SdkContractImports imports, CancellationToken cancellationToken)
    {
        var target = repository.Target;
        if (await sources.VersionOfAsync(target.Api, cancellationToken) is not { } version
            || !imports.ShouldImport(target, version)
            || await sources.OriginOfAsync(new ApiIdentity(target.Api, version), cancellationToken) is not { } origin)
        {
            return;
        }

        var identity = await sources.IdentityOfAsync(target, cancellationToken) ?? throw new SdkRepositoryNotReachableException(repository.Repository);
        if (!imports.Recognises(target, identity))
        {
            throw new SdkRepositoryReplacedException(repository.Repository, identity);
        }

        var imported = new SdkContractImported(new KnownSdk(target, identity.Id), new ContractRevision(version, origin));
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(new SdkContractImportId(pass, target), imported, budget.Token);
        await events.PublishAsync(imported, budget.Token);
    }
}
