using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="PlanApiClientQuery"/> (FR-401, FR-410, EP-004-S02): checks the language asked is delivered (only
/// <c>csharp</c>, Q1), then that Kiota is installed at the version Foundry pins (AC-04, Q4), then reads the contract in force
/// of the API as the catalogue serves it to the person (AC-01, Q6), and names the client after the API (Q5). It writes
/// nothing: the command line hands the plan to Kiota, which writes the client. Refused with
/// <see cref="ClientLanguageNotAvailableException"/>, <see cref="ClientGeneratorMissingException"/>, or the refusal of the
/// Foundry instance for an API it does not serve to the person.
/// </summary>
public sealed class PlanApiClientUseCase(
    IPinnedClientGenerator pinned,
    IInstalledClientGeneratorGateway installed,
    IClientContractsGateway contracts)
{
    public async Task<ApiClientPlanViewModel> HandleAsync(PlanApiClientQuery query, CancellationToken cancellationToken)
    {
        var language = ClientLanguage.Of(query.Language);
        var name = ClientName.Of(query.Api);
        var generator = pinned.Generator();
        generator.Require(await installed.VersionAsync(cancellationToken));
        var contract = await contracts.ServedAsync(query.Api, cancellationToken);
        return new ApiClientPlanViewModel(contract.Api, contract.Content, language.Value, name.ClassName, name.Value, name.Folder, generator.Version.Value);
    }
}
