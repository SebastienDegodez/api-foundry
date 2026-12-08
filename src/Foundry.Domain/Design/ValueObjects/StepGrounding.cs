using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Grounds the steps of one scenario in the contract, in order (E3.2 to E3.4): each matched step's operation and success
/// status, its criteria, the inputs the links of the closest earlier grounded steps feed (the contract's, then the
/// team's, then those deduced from traffic), then its example.
/// </summary>
internal sealed partial class StepGrounding
{
    private static readonly string[] Expressions = ["$response.body#", "$response.header."];

    private readonly LinkedContract contract;
    private readonly List<ComposedStep> steps = [];

    internal StepGrounding(LinkedContract contract)
    {
        this.contract = contract;
    }

    internal void Flag(StepHeading heading, StepFlag flag, string detail)
    {
        steps.Add(new ComposedStep(heading, new FlaggedStep(flag, detail)));
    }

    internal void Ground(StepHeading heading, MatchedStep matched)
    {
        steps.Add(new ComposedStep(heading, Verdict(heading, matched)));
    }

    /// <summary>
    /// How many values the step captured that name no enumerated field of its operation (an outline
    /// <c>&lt;placeholder&gt;</c> among them): they become no criterion.
    /// </summary>
    internal int Ignored(MatchedStep matched) =>
        contract.Operations().Find(matched.Operation) is { } operation
            ? matched.Captures.Keys.Count(name => operation.Fields().All(field => field.Name != name))
            : 0;

    internal ValueList<ComposedStep> Steps() => steps.ToValueList();

    /// <summary>An identifier Arazzo takes as it is: letters, digits, <c>_</c> and <c>-</c>.</summary>
    internal static bool Plain(string identifier) => PlainName().IsMatch(identifier);

    private IStepVerdict Verdict(StepHeading heading, MatchedStep matched)
    {
        if (contract.Operations().Find(matched.Operation) is not { } operation)
        {
            return new FlaggedStep(StepFlag.NoOperation, matched.Operation.Value);
        }

        if (operation.Success() is not { } success)
        {
            return new FlaggedStep(StepFlag.NoSuccessResponse, operation.Key.Value);
        }

        if (Outside(operation, matched.Captures) is { } outside)
        {
            return new FlaggedStep(StepFlag.CriterionOutsideContract, outside);
        }

        var inputs = new List<ChainedInput>();
        DeclaredParameter? unchained = null;
        foreach (var parameter in operation.Parameters().TakeWhile(_ => unchained is null))
        {
            var output = Producer(operation, parameter);
            inputs.AddRange(new[] { output }.OfType<LinkedOutput>().Select(linked => new ChainedInput(parameter, linked)));
            unchained = output is null && parameter.Place == ParameterPlace.Path ? parameter : null;
        }

        return unchained is not null
            ? new FlaggedStep(StepFlag.UnchainedParameter, unchained.Name)
            : Example(
                heading,
                operation,
                new StepWiring(
                    new ChainedInputs(inputs.ToValueList()),
                    new StepCriteria(success, Criteria(operation, matched.Captures))));
    }

    private IStepVerdict Example(StepHeading heading, WorkflowOperation operation, StepWiring wiring)
    {
        var candidates = ExampleChoice.Nameable(operation.Examples());
        if (candidates.Count == 0)
        {
            return new FlaggedStep(StepFlag.NoExample, operation.Key.Value);
        }

        return ExampleChoice.Coherent(candidates, wiring.Criteria.Fields, wiring.Inputs.Inputs, ChosenOf) is { } chosen
            ? new GroundedStep(new StepCall(StepIdFor(heading, operation), new ChosenExample(operation, chosen)), wiring)
            : new FlaggedStep(StepFlag.NoCoherentExample, operation.Key.Value);
    }

    private static string? Outside(WorkflowOperation operation, IReadOnlyDictionary<string, string> captures) =>
        operation.Fields().Where(field => captures.ContainsKey(field.Name))
            .Where(field => !Allowed(field, captures[field.Name])).Select(field => field.Name).FirstOrDefault();

    private static ValueList<FieldCriterion> Criteria(WorkflowOperation operation, IReadOnlyDictionary<string, string> captures) =>
        operation.Fields().Where(field => captures.ContainsKey(field.Name))
            .Select(field => new FieldCriterion(field.Name, captures[field.Name])).ToValueList();

    private static bool Allowed(EnumeratedField field, string value) =>
        PlainName().IsMatch(field.Name) && field.Values.Contains(value) && SafeName.Writable(value);

    private LinkedOutput? Producer(WorkflowOperation operation, DeclaredParameter parameter) =>
        steps.AsEnumerable().Reverse().Select(step => step.Verdict).OfType<GroundedStep>()
            .SelectMany(producer => contract.Links(producer.Call.Example.Operation)
                .Where(traced => operation.TargetedBy(traced.Link))
                .SelectMany(traced => traced.Link.Parameters
                    .Select(link => new LinkedOutput(new OutputSource(producer.Call.Id, traced.Origin), link))))
            .Where(output => Feeds(output, parameter)).FirstOrDefault(Free);

    private static bool Feeds(LinkedOutput output, DeclaredParameter parameter)
    {
        var written = output.Link.Name;
        var located = !written.Contains('.') || written == parameter.Place.Code() + "." + parameter.Name;
        return located && output.Name() == parameter.Name && OutputName().IsMatch(output.Name())
            && Expressions.Any(prefix => output.Expression().StartsWith(prefix, StringComparison.Ordinal))
            && SafeName.Writable(output.Expression());
    }

    /// <summary>No later step already takes an output of that name with another expression.</summary>
    private bool Free(LinkedOutput output) =>
        Grounded().SelectMany(step => step.Wiring.Inputs.Inputs).Select(input => input.Output)
            .Where(taken => taken.Producer().Equals(output.Producer()) && taken.Name() == output.Name())
            .All(taken => taken.Expression() == output.Expression());

    // Stryker disable once Linq : ChosenOf only gets the id of an earlier grounded step (Producer reads them), First never misses
    private NamedExample? ChosenOf(StepId id) =>
        Grounded().Where(step => step.Call.Id.Equals(id)).Select(step => step.Call.Example.Example).FirstOrDefault();

    private StepId StepIdFor(StepHeading heading, WorkflowOperation operation)
    {
        var baseName = operation.Identifier() is { } identifier && Plain(identifier) ? identifier : "step-" + heading.Position;
        var taken = Grounded().Select(step => step.Call.Id.Value).ToList();
        // Stryker disable once Linq : the ranks never end and the taken ids are finite, First never misses
        return new StepId(
            Enumerable.Range(1, int.MaxValue).Select(rank => rank == 1 ? baseName : baseName + "-" + rank)
                .First(id => !taken.Contains(id)));
    }

    private IEnumerable<GroundedStep> Grounded() => steps.Select(step => step.Verdict).OfType<GroundedStep>();

    [GeneratedRegex(@"\A[A-Za-z0-9_\-]{1,64}\z")]
    private static partial Regex PlainName();

    [GeneratedRegex(@"\A[a-zA-Z0-9.\-_]{1,64}\z")]
    private static partial Regex OutputName();
}
