using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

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
        var locked = await locks.LockOfAsync(client, cancellationToken) ?? throw await AbsentAsync(query.Api, cancellationToken);
        locked.RequireDotNet(query.Api);
        var generator = pinned.Generator();
        generator.Require(await installed.VersionAsync(cancellationToken));
        locked.RequireWrittenBy(generator);
        var migration = new ClientMigration(new(query.Api, locked.VersionOf(client)), query.To);
        var breaking = (await sources.ComparisonsOfAsync(query.Api, cancellationToken)).Of(migration).Breaking(locked.Filters);
        var contract = await sources.ContractOfAsync(migration.Target, cancellationToken);
        var plan = ApiClientPlanViewModel.Of(contract, client, locked.Filters, generator);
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

    /// <summary>The refusal of a repository without a .NET client of this API, naming the one Foundry generated there in another language.</summary>
    private async Task<ClientNotGeneratedException> AbsentAsync(ApiName api, CancellationToken cancellationToken)
    {
        foreach (var client in ClientLanguage.Delivered.Where(language => language != ClientLanguage.CSharp).Select(language => ClientName.Of(api, language)))
        {
            if (await HeldAsync(client, cancellationToken) is { } locked)
            {
                return new ClientNotGeneratedException(client, locked.Code.Language);
            }
        }
        return new ClientNotGeneratedException(api, null);
    }

    /// <summary>The lock of that client; none when its folder holds that of another client, or a lock that cannot be read: no .NET code either way.</summary>
    private async Task<ClientLock?> HeldAsync(ClientName client, CancellationToken cancellationToken)
    {
        try
        {
            return await locks.LockOfAsync(client, cancellationToken) is { } locked && locked.IsHeldBy(client) ? locked : null;
        }
        catch (ClientLockUnreadableException)
        {
            return null;
        }
    }
}
