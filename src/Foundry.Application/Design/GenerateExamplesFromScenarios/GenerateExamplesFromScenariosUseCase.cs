using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateExamplesFromScenariosCommand"/>: requires the team space's generation settings, reads the
/// contract, links the scenarios to its operations, designs one example per <c>Examples</c> row of each linked scenario
/// with the rows as rank 2 of the value resolution (PRD §9), its team's dictionaries at rank 3 and its generators drawing
/// from the <see cref="IDrawSource"/> port keyed by the seed, writes the valid ones as the API's APIExamples file and
/// submits the file and one review item per example, with its scenario (E1.3), a note for each dictionary whose field the
/// contract lacks and a note <c>UncoveredScenario</c> for each scenario nothing links and <c>ScenarioWithoutExample</c>
/// for each linked one that gives no example (E5.2) as a proposal.
/// </summary>
public sealed class GenerateExamplesFromScenariosUseCase(
    IGenerationSettings generationSettings,
    IContractReaderGateway contractReader,
    IScenarioLinkSources scenarioSources,
    IApiExamplesWriterGateway apiExamplesWriter,
    IProposalSubmissions submitProposal,
    IDrawSource draws)
{
    public void Generate(GenerateExamplesFromScenariosCommand command)
    {
        var settings = generationSettings.Of(command.TeamSpaceId);
        var contract = contractReader.Read(command.Contract);
        var api = contract.Api;
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var mappings = scenarioSources.Mappings(command.TeamSpaceId);
        var coverage = ScenarioLinker.Link([.. command.Features.SelectMany(scenarioSources.Read)], mappings, contract.OperationKeys());
        var examples = ScenarioExampleDesigner.Design(
            contract,
            coverage,
            ValueResolution.Of(settings.Seed, settings.Examples, ValueLanguage.Of(settings.Language), draws)
                .With(dictionaries)
                .With(TeamDictionaryDrafts.Memory(settings, draws)));
        var slug = ApiSlug.Of(api);
        var file = new SubmittedFile(new ExamplesFileName(slug).Path(), apiExamplesWriter.Write(api, examples.Valid()));
        submitProposal.Submit(new SubmitProposalCommand(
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
