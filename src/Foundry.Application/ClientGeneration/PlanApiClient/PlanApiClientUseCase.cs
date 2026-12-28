using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="PlanApiClientQuery"/> (FR-401, FR-405, FR-410, EP-004-S02, EP-004-S04): checks the language asked is
/// delivered, then that Kiota is installed at the version Foundry pins, then reads the lock Kiota wrote beside the client of that
/// language, if any, that of no other client. What the repository alone can refuse is thus told without a call; then the instance is
/// asked whether it offers the language, the client is named, in Go by the module of the project, and the contract the catalogue
/// serves to the person is read: the version of the lock unless there is none or <c>--update</c> asks for the one in force. The operations asked with <c>--ops</c> become the filters of Kiota, else
/// those of the lock are passed again; an operation asked or locked that the contract does not hold refuses the plan. A lock written by another
/// version of Kiota than the pinned one is named in the plan, for the command line to warn, never refused. It writes
/// nothing: the command line hands the plan to Kiota, which writes the client and its lock. Refused with
/// <see cref="ClientLanguageNotAvailableException"/>, <see cref="ClientLanguageNotOfferedException"/>, <see cref="ClientGeneratorMissingException"/>,
/// <see cref="GoModuleMissingException"/>,
/// <see cref="ClientLockUnreadableException"/>, <see cref="ClientOfAnotherLanguageException"/>,
/// <see cref="ClientOfAnotherApiException"/>, <see cref="ClientLockNotFromFoundryException"/>,
/// <see cref="LockedVersionNotServedException"/>, <see cref="OperationsNotInContractException"/>,
/// <see cref="LockedOperationsNotInContractException"/>, <see cref="ContractVersionUnnamableException"/>, or the refusal of the Foundry instance for an API it does not serve to
/// the person.
/// </summary>
public sealed class PlanApiClientUseCase(
    IPinnedClientGenerator pinned,
    IInstalledClientGeneratorGateway installed,
    IClientContractsGateway contracts,
    IClientLocksGateway locks,
    IGoModulesGateway modules)
{
    public async Task<ApiClientPlanViewModel> HandleAsync(PlanApiClientQuery query, CancellationToken cancellationToken)
    {
        var language = ClientLanguage.Of(query.Language);
        var name = ClientName.Of(query.Api, language);
        var generator = pinned.Generator();
        generator.Require(await installed.VersionAsync(cancellationToken));
        var request = new GenerationRequest(OperationSelection.Of(query.Operations), query.Update);
        var locked = await locks.LockOfAsync(name, cancellationToken);
        locked?.RequireHeldBy(name);
        var version = request.VersionFrom(locked, name);
        (await contracts.OfferedAsync(cancellationToken)).Require(language);
        var space = name.NamespaceIn(await modules.ModuleAsync(cancellationToken));
        var contract = await contracts.ServedAsync(query.Api, version, cancellationToken)
            ?? throw new LockedVersionNotServedException(new ApiIdentity(query.Api, version!), language);
        return ApiClientPlanViewModel.Of(contract, name, request.FiltersFrom(contract.Operations, locked), generator) with
        {
            Namespace = space,
            Packages = pinned.PackagesOf(language),
            LockedGeneratorVersion = locked?.WrittenByOtherThan(generator)?.Value,
        };
    }
}
