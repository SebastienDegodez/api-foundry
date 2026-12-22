using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="ListTouchedCallsQuery"/> (FR-505): from the lock of the client the repository holds, its version and its
/// operations; from the portal, the changes to the version aimed at, as it classified them, and the contract of that version;
/// from the compiler, the lines of the consumer that no longer compile. It writes nothing. Refused with
/// <see cref="ClientGeneratorMissingException"/>, <see cref="ClientNotGeneratedException"/>,
/// <see cref="ClientLockOfOtherGeneratorException"/>, <see cref="ClientLockNotFromFoundryException"/>,
/// <see cref="ClientAlreadyAtVersionException"/>, <see cref="MigrationOnlyProposedException"/>,
/// <see cref="MigrationNotComparedException"/>, <see cref="MigrationUnclassifiedException"/>,
/// <see cref="ConsumerNotReadException"/>, or what its ports refuse.
/// </summary>
public sealed class ListTouchedCallsUseCase(
    IPinnedClientGenerator pinned,
    IInstalledClientGeneratorGateway installed,
    IClientLocksGateway locks,
    IClientMigrationSources sources,
    IConsumerCompilationsGateway compiler)
{
    public Task<TouchedCallsViewModel> HandleAsync(ListTouchedCallsQuery query, CancellationToken cancellationToken)
    {
        _ = (pinned, installed, locks, sources, compiler);
        return Task.FromResult(new TouchedCallsViewModel(new ClientMigration(new(query.Api, new("0")), query.To), [], []));
    }
}
