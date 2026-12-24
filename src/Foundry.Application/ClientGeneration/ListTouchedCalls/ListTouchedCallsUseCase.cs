using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="ListTouchedCallsQuery"/> (FR-505): from the lock of the client the repository holds, its version and its
/// operations; from the portal, the changes to the version aimed at, as it classified them, their migration guides published
/// (FR-304), and the contract of that version; from the compiler, the lines of the consumer that no longer compile, and what
/// the guides make of them. It writes nothing: a fix is only proposed. Refused with
/// <see cref="ClientNotGeneratedException"/>, <see cref="ClientGeneratorMissingException"/>,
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
    public async Task<TouchedCallsViewModel> HandleAsync(ListTouchedCallsQuery query, CancellationToken cancellationToken)
    {
        var client = ClientName.Of(query.Api);
        // The repository first: one without .NET code to migrate is refused before Kiota, dotnet or the portal is asked anything.
        var locked = await locks.LockOfAsync(client, cancellationToken) ?? throw new ClientNotGeneratedException(query.Api, null);
        locked.RequireDotNet(query.Api);
        var generator = pinned.Generator();
        generator.Require(await installed.VersionAsync(cancellationToken));
        locked.RequireWrittenBy(generator);
        var migration = new ClientMigration(new(query.Api, locked.VersionOf(client)), query.To);
        var breaking = (await sources.ComparisonsOfAsync(query.Api, cancellationToken)).Of(migration).Breaking(locked.Filters);
        var contract = await sources.ContractOfAsync(migration.Target, cancellationToken);
        var plan = ApiClientPlanViewModel.Of(contract, client, ClientLanguage.CSharp, locked.Filters, generator);
        var (compiled, fixes) = await compiler.CompileAsync(plan, breaking, cancellationToken);
        return new TouchedCallsViewModel(migration, compiled.TouchedCalls(), compiled.ChangesToCheck())
        {
            Unexplained = compiled.UnexplainedLines(),
            Unread = compiled.Unread(),
            AlreadyFailing = compiled.AlreadyFailing(),
            Fixes = [.. fixes.Select(fix => new CallFixViewModel(fix.Call, fix.Answer.Missing, fixes.LinesOf(fix)))],
            Files = fixes.Files(),
        };
    }
}
