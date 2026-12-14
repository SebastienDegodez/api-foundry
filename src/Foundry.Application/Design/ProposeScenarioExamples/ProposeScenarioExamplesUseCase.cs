using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateExamplesFromScenariosCommand"/> (E1.3) under the bounds of the feature files
/// (<see cref="ScenarioFileBounds"/>, checked first) and the API ownership rule: refused with
/// <c>ApiOwnedByAnotherTeam</c> when Microcks holds the API of the contract and another team owns it
/// (<see cref="IOwnedApis"/>, read through <see cref="IScenarioExampleSources"/>); generated otherwise.
/// </summary>
public sealed class ProposeScenarioExamplesUseCase(IScenarioExampleSources sources, IProposalSubmissions submissions)
{
    public async Task HandleAsync(GenerateExamplesFromScenariosCommand command, CancellationToken cancellationToken)
    {
        ScenarioFileBounds.Bounded(command.Features);
        await sources.Owned().RequireChangeOfAsync(command.TeamSpaceId, command.Contract, cancellationToken);
        var settings = await sources.SettingsAsync(command.TeamSpaceId, cancellationToken);
        var contract = await sources.ReadAsync(command.Contract, cancellationToken);
        var api = contract.Api;
        var draws = sources.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var mappings = await sources.MappingsAsync(command.TeamSpaceId, cancellationToken);
        var scenarios = new List<Scenario>();
        foreach (var feature in command.Features)
        {
            scenarios.AddRange(await sources.ReadAsync(feature, cancellationToken));
        }
        var coverage = ScenarioLinker.Link([.. scenarios], mappings, contract.OperationKeys());
        var examples = ScenarioExampleDesigner.Design(
            contract,
            coverage,
            ValueResolution.Of(settings.Seed, settings.Examples, ValueLanguage.Of(settings.Language), draws)
                .With(dictionaries)
                .With(TeamDictionaryDrafts.Memory(settings, draws)));
        var slug = ApiSlug.Of(api);
        var file = new SubmittedFile(new ExamplesFileName(slug).Path(), await sources.Writer().WriteAsync(api, examples.Valid(), cancellationToken));
        await submissions.SubmitAsync(
            new SubmitProposalCommand(
                command.ProposalId,
                command.TeamSpaceId,
                api.Name.Value,
                api.Version.Value,
                slug.Value,
                [file],
                [.. examples.Stream().Select(ExampleDrafts.Draft)],
                [],
                [],
                [.. TeamDictionaryDrafts.UnusedIn(dictionaries, contract).Concat(ScenarioExampleGenerations.Untraced(coverage, examples))],
                new SubmittedFile(command.Contract.Name, command.Contract.Content)),
            cancellationToken);
    }
}
