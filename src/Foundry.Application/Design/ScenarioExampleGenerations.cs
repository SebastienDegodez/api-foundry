using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Design;

/// <summary>
/// The notes of a scenario proposal (E5.2): <c>UncoveredScenario</c> for each scenario nothing links and
/// <c>ScenarioWithoutExample</c> for each linked one that gives no example. <c>ProposeScenarioExamples</c> runs the generation
/// itself (bounds, API ownership rule, reads, design, writing, submission) and takes these notes from here.
/// </summary>
internal static class ScenarioExampleGenerations
{
    internal static IEnumerable<ProposalNoteDraft> Untraced(ScenarioCoverage coverage, ExampleSet examples) =>
        Notes(ProposalNote.UncoveredScenario, coverage.UncoveredScenarios())
            .Concat(Notes(ProposalNote.ScenarioWithoutExample, coverage.WithoutExample(examples)));

    private static IEnumerable<ProposalNoteDraft> Notes(string reason, IReadOnlyList<ScenarioReference> scenarios) =>
        scenarios.Select(scenario => new ProposalNoteDraft(reason, [scenario.Text()]));
}
