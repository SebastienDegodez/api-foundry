using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The generation of the examples a team's Gherkin scenarios produce for a contract, as a proposal (E1.3): the scenarios
/// are linked to the contract's operations, one example is designed per <c>Examples</c> row of each linked scenario, with the
/// rows as rank 2 of the value resolution (PRD §9), the team's dictionaries at rank 3 and its generators drawing from the seeded
/// draws. The valid examples are written as the API's APIExamples file and submitted with one review item per example and its
/// scenario, a note for each dictionary whose field the contract lacks (<c>UnusedDictionary</c>), a note
/// <c>UncoveredScenario</c> for each scenario nothing links and <c>ScenarioWithoutExample</c> for each linked one that gives
/// no example (E5.2). <c>ProposeScenarioExamples</c> checks the bounds and the API ownership rule first, then calls it.
/// </summary>
internal static class ScenarioExampleGenerations
{
    internal static void Generate(GenerateExamplesFromScenariosCommand command, IScenarioExampleSources sources, IProposalSubmissions submissions)
    {
        var settings = sources.Settings(command.TeamSpaceId);
        var contract = sources.Read(command.Contract);
        var api = contract.Api;
        var draws = sources.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var mappings = sources.Mappings(command.TeamSpaceId);
        var scenarios = new List<Scenario>();
        foreach (var feature in command.Features)
        {
            scenarios.AddRange(sources.Read(feature));
        }
        var coverage = ScenarioLinker.Link([.. scenarios], mappings, contract.OperationKeys());
        var examples = ScenarioExampleDesigner.Design(
            contract,
            coverage,
            ValueResolution.Of(settings.Seed, settings.Examples, ValueLanguage.Of(settings.Language), draws)
                .With(dictionaries)
                .With(TeamDictionaryDrafts.Memory(settings, draws)));
        var slug = ApiSlug.Of(api);
        var file = new SubmittedFile(new ExamplesFileName(slug).Path(), sources.Writer().Write(api, examples.Valid()));
        submissions.Submit(new SubmitProposalCommand(
            command.ProposalId,
            command.TeamSpaceId,
            api.Name.Value,
            api.Version.Value,
            slug.Value,
            [file],
            [.. examples.Stream().Select(ExampleDrafts.Draft)],
            [],
            [],
            [.. TeamDictionaryDrafts.UnusedIn(dictionaries, contract).Concat(Untraced(coverage, examples))],
            new SubmittedFile(command.Contract.Name, command.Contract.Content)));
    }

    private static IEnumerable<ProposalNoteDraft> Untraced(ScenarioCoverage coverage, ExampleSet examples) =>
        Notes(ProposalNote.UncoveredScenario, coverage.UncoveredScenarios())
            .Concat(Notes(ProposalNote.ScenarioWithoutExample, coverage.WithoutExample(examples)));

    private static IEnumerable<ProposalNoteDraft> Notes(string reason, IReadOnlyList<ScenarioReference> scenarios) =>
        scenarios.Select(scenario => new ProposalNoteDraft(reason, [scenario.Text()]));
}
