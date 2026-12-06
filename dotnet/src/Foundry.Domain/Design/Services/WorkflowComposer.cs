using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Composes the Arazzo workflow of each Gherkin scenario from the contract (E3.1 to E3.4), pure and deterministic: at
/// most <see cref="MostScenarios"/> scenarios, <see cref="MostSteps"/> steps a scenario and <see cref="LongestStep"/>
/// characters a step; each step takes the operation of the first step pattern it matches, then is grounded or flagged
/// (<see cref="StepGrounding"/>). A workflow is built only when every step is grounded. A captured value that names no
/// enumerated field of the operation becomes no criterion and is counted <c>capture</c>.
/// </summary>
public static class WorkflowComposer
{
    internal const int MostScenarios = 100;
    internal const int MostSteps = 20;
    internal const int LongestStep = 300;
    private const string Unnamed = "workflow";
    private const string Match = "match";
    private const string Capture = "capture";
    private const string Arrow = " → ";
    private const string Traffic = "traffic";

    public static ComposedWorkflows Compose(IReadOnlyList<Scenario> scenarios, StepPatterns patterns, WorkflowContract contract) =>
        Compose(scenarios, patterns, new LinkedContract(contract, ProducerLinks.None()));

    /// <summary>The workflows of these scenarios, their links from the contract, then from the other sources (E3.4).</summary>
    public static ComposedWorkflows Compose(IReadOnlyList<Scenario> scenarios, StepPatterns patterns, LinkedContract contract)
    {
        var ids = new WorkflowIds([], Unnamed);
        var omitted = new OrderedDictionary<string, int> { [Match] = 0, [Capture] = 0 };
        var workflows = new List<ScenarioWorkflow>();
        foreach (var scenario in scenarios.Take(MostScenarios).ToList())
        {
            workflows.Add(Workflow(scenario, patterns, contract, ids, omitted));
        }

        return new ComposedWorkflows(
            workflows.ToValueList(),
            new WorkflowOmissions(
                new[] { new WorkflowOmission("scenario", scenarios.Count - workflows.Count), new WorkflowOmission("pattern", patterns.Unread) }
                    .Concat(omitted.Select(entry => new WorkflowOmission(entry.Key, entry.Value)))));
    }

    /// <summary>
    /// The workflow of each journey (E3.1): its proposed sequence grounded step by step as a scenario's, each step the
    /// operation as text; its id <c>traffic-</c> and the first operation's identifier in ASCII, an id no scenario or
    /// lifecycle takes (<see cref="WorkflowIds"/>); its title the identifier of each step joined by <c> → </c>.
    /// </summary>
    public static IReadOnlyList<JourneyWorkflow> Compose(Journeys journeys, LinkedContract contract)
    {
        var ids = new WorkflowIds([], Unnamed);
        return journeys.Items.Select(journey => new JourneyWorkflow(journey, Journey(journey, contract, ids))).ToList();
    }

    private static ScenarioWorkflow Workflow(
        Scenario scenario,
        StepPatterns patterns,
        LinkedContract contract,
        WorkflowIds ids,
        OrderedDictionary<string, int> omitted)
    {
        var grounding = new StepGrounding(contract);
        var steps = scenario.Run();
        var omissions = Enumerable.Range(0, Math.Min(MostSteps, steps.Count))
            .Select(index => Step(grounding, new StepHeading(index + 1, steps[index]), patterns)).SelectMany(list => list);
        foreach (var omission in omissions)
        {
            omitted[omission.Kind] = unchecked(omitted[omission.Kind] + omission.Count);
        }

        if (steps.Count > MostSteps)
        {
            grounding.Flag(
                new StepHeading(MostSteps + 1, steps[MostSteps]),
                StepFlag.TooManySteps,
                steps.Count.ToString(CultureInfo.InvariantCulture));
        }

        return new ScenarioWorkflow(
            new WorkflowHeading(scenario.Heading.Title, ids.Next(scenario.Reference().Name)),
            new WorkflowSteps(grounding.Steps()));
    }

    /// <summary>Grounds or flags one step; answers the pattern matches it abandoned and the captured values it ignored.</summary>
    private static WorkflowOmission[] Step(StepGrounding grounding, StepHeading heading, StepPatterns patterns)
    {
        if (heading.Text.Length > LongestStep)
        {
            grounding.Flag(heading, StepFlag.StepTooLong, LongestStep.ToString(CultureInfo.InvariantCulture));
            return [];
        }

        var match = patterns.Match(heading.Text);
        if (match.Step is not { } matched)
        {
            grounding.Flag(heading, StepFlag.NoOperation, string.Empty);
            return Omissions(match, 0);
        }

        grounding.Ground(heading, matched);
        return Omissions(match, grounding.Ignored(matched));
    }

    private static WorkflowOmission[] Omissions(PatternMatch match, int ignored) =>
        [new WorkflowOmission(Match, match.Abandoned), new WorkflowOmission(Capture, ignored)];

    private static ScenarioWorkflow Journey(Journey journey, LinkedContract contract, WorkflowIds ids)
    {
        var operations = journey.Proposed.Steps.Operations;
        var grounding = new StepGrounding(contract);
        foreach (var index in Enumerable.Range(0, Math.Min(MostSteps, operations.Count)))
        {
            grounding.Ground(new StepHeading(index + 1, operations[index].Value), new MatchedStep(operations[index], []));
        }

        if (operations.Count > MostSteps)
        {
            grounding.Flag(
                new StepHeading(MostSteps + 1, operations[MostSteps].Value),
                StepFlag.TooManySteps,
                operations.Count.ToString(CultureInfo.InvariantCulture));
        }

        var id = ids.Journey(Identifier(contract, operations[0]));
        var title = string.Join(Arrow, operations.Select(operation => Identifier(contract, operation)));
        return new ScenarioWorkflow(
            new WorkflowHeading(new ScenarioTitle(new ScenarioReference(Traffic, id.Value), title), id),
            new WorkflowSteps(grounding.Steps()));
    }

    /// <summary>The operation's plain <c>operationId</c>, else the operation itself.</summary>
    private static string Identifier(LinkedContract contract, OperationKey operation) =>
        contract.Operations().Find(operation)?.Identifier() is { } identifier && StepGrounding.Plain(identifier)
            ? identifier
            : operation.Value;
}
