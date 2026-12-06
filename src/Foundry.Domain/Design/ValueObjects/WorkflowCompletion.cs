using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Gives the steps of one written workflow their examples, in order (E3.8, E3.4): each step on the operation it names,
/// the values its parameters take from the outputs of the earlier steps' examples or as it writes them for a path or
/// query parameter, its criteria, then the first named example of the contract that holds them, else a designed one.
/// </summary>
internal sealed partial class WorkflowCompletion
{
    private const string Body = "$response.body#";
    private const string StatusDetail = "$statusCode";

    private readonly StepSources sources;
    private readonly CompletionLog log = new();

    internal WorkflowCompletion(SourcedOperations operations, DesignedExamples designed)
    {
        sources = new StepSources(operations, designed);
    }

    internal CompletedWorkflow Complete(WrittenWorkflow workflow)
    {
        var steps = workflow.Steps;
        foreach (var index in Enumerable.Range(0, Math.Min(WorkflowComposer.MostSteps, steps.Count)))
        {
            log.Add(new StepHeading(index + 1, steps[index].StepId), steps[index], Outcome(workflow.WorkflowId, steps[index]));
        }

        if (steps.Count > WorkflowComposer.MostSteps)
        {
            var next = steps[WorkflowComposer.MostSteps];
            log.Add(
                new StepHeading(WorkflowComposer.MostSteps + 1, next.StepId),
                next,
                new FlaggedStep(StepFlag.TooManySteps, steps.Count.ToString(CultureInfo.InvariantCulture)));
        }

        return new CompletedWorkflow(workflow.WorkflowId, log.Steps.ToValueList());
    }

    private IStepOutcome Outcome(string workflowId, WrittenStep step)
    {
        if (sources.Operations.Named(step.Call.Operation) is not { } operation)
        {
            return new FlaggedStep(StepFlag.NoOperation, sources.Operations.Detail(step.Call.Operation));
        }

        if (operation.Success() is null)
        {
            return new FlaggedStep(StepFlag.NoSuccessResponse, operation.Key.Value);
        }

        var conditions = step.Call.Exchange.Results.Criteria;
        if (OtherStatus(operation, conditions))
        {
            return new FlaggedStep(StepFlag.CriterionOutsideContract, StatusDetail);
        }

        var criteria = Criteria(conditions);
        if (criteria.Where(criterion => Outside(operation, criterion)).Select(criterion => criterion.Field).FirstOrDefault() is { } outside)
        {
            return new FlaggedStep(StepFlag.CriterionOutsideContract, outside);
        }

        var parameters = step.Call.Exchange.Parameters;
        var values = log.Propagated(parameters).Concat(Literals(operation, parameters)).ToList();
        return Choose(operation, "arazzo " + workflowId + " " + step.StepId, new StepRequirements(values.ToValueList(), criteria));
    }

    /// <summary>
    /// Whether a condition <c>$statusCode == &lt;code&gt;</c> asks a status other than the success the example answers:
    /// the first the contract declares.
    /// </summary>
    private static bool OtherStatus(WorkflowOperation operation, IReadOnlyList<string> conditions) =>
        conditions.Select(condition => StatusCode().Match(PlainText.Strip(condition))).Where(match => match.Success)
            .Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))
            .Any(code => operation.Success() is not { } success || success.Code != code);

    /// <summary>
    /// Each path or query parameter of the operation the step writes as a plain value (<c>ORD-7</c>), not as a runtime
    /// expression: the example takes it as written.
    /// </summary>
    private static List<PropagatedValue> Literals(WorkflowOperation operation, IReadOnlyDictionary<string, string> parameters) =>
        parameters.Where(parameter => !parameter.Value.Contains('$') && Addressed(operation, parameter.Key))
            .Select(parameter => new PropagatedValue(parameter.Key, new PropagatedSource(parameter.Value, parameter.Value)))
            .ToList();

    private static bool Addressed(WorkflowOperation operation, string name) =>
        operation.Parameters().Any(declared => declared.Name == name
            && (declared.Place == ParameterPlace.Path || declared.Place == ParameterPlace.Query));

    private IStepOutcome Choose(WorkflowOperation operation, string name, StepRequirements requirements)
    {
        var named = ExampleChoice.Nameable(operation.Examples());
        if (named.FirstOrDefault(requirements.HeldBy) is { } reused)
        {
            return new GivenExample(
                new ChosenExample(operation, reused),
                new ExampleProvenance(ExampleReuse.Reused, requirements.Values));
        }

        if (requirements.Values.Count > 0 && named.Any(requirements.PropagatedTo))
        {
            return new FlaggedStep(StepFlag.NoCoherentExample, operation.Key.Value);
        }

        return sources.Designed.Give(operation, name, requirements);
    }

    private static bool Outside(WorkflowOperation operation, FieldCriterion criterion) =>
        operation.Fields().Where(field => field.Name == criterion.Field)
            .Any(field => !field.Values.Contains(criterion.Value));

    private static ValueList<FieldCriterion> Criteria(IReadOnlyList<string> conditions) =>
        conditions.Select(condition => Criterion().Match(PlainText.Strip(condition))).Where(match => match.Success)
            .Select(match => new FieldCriterion(match.Groups[1].Value, match.Groups[2].Value)).ToValueList();

    [GeneratedRegex(@"\A\$statusCode[ \t\n\x0B\f\r]*==[ \t\n\x0B\f\r]*([0-9]{3})\z")]
    private static partial Regex StatusCode();

    [GeneratedRegex(@"\A\$response\.body#/([A-Za-z0-9_\-]{1,64})[ \t\n\x0B\f\r]*==[ \t\n\x0B\f\r]*'([^']{0,100})'\z")]
    private static partial Regex Criterion();

    /// <summary>The operations of the contract and the examples designed in the request.</summary>
    private sealed record StepSources(SourcedOperations Operations, DesignedExamples Designed);

    /// <summary>The steps completed so far and, by <c>stepId</c>, the values the outputs of their examples answer.</summary>
    private sealed partial class CompletionLog
    {
        private readonly Dictionary<string, OrderedDictionary<string, string>> outputs = new(StringComparer.Ordinal);

        internal List<CompletedStep> Steps { get; } = [];

        internal void Add(StepHeading heading, WrittenStep step, IStepOutcome outcome)
        {
            Steps.Add(new CompletedStep(heading, outcome));
            if (outcome is GivenExample given)
            {
                outputs.TryAdd(step.StepId, Answered(step, given));
            }
        }

        /// <summary>
        /// Each parameter written <c>$steps.&lt;id&gt;.outputs.&lt;name&gt;</c> whose earlier step's example answers
        /// that output, with that value.
        /// </summary>
        internal List<PropagatedValue> Propagated(IReadOnlyDictionary<string, string> parameters) =>
            parameters.Select(Reference).OfType<PropagatedValue>().ToList();

        private static OrderedDictionary<string, string> Answered(WrittenStep step, GivenExample given)
        {
            var values = new OrderedDictionary<string, string>();
            var answered = step.Call.Exchange.Results.Outputs.Where(output => output.Value.StartsWith(Body, StringComparison.Ordinal))
                .Select(output => (output.Key, Value: given.Chosen.Example.Scalars.Body.GetValueOrDefault(output.Value[Body.Length..])))
                .Where(output => output.Value is not null);
            foreach (var (name, value) in answered)
            {
                values[name] = value!;
            }

            return values;
        }

        private PropagatedValue? Reference(KeyValuePair<string, string> parameter)
        {
            var written = PlainText.Strip(parameter.Value);
            var reference = StepOutput().Match(written);
            return reference.Success
                && outputs.TryGetValue(reference.Groups[1].Value, out var answered)
                && answered.TryGetValue(reference.Groups[2].Value, out var value)
                ? new PropagatedValue(parameter.Key, new PropagatedSource(written, value))
                : null;
        }

        [GeneratedRegex(@"\A\$steps\.([A-Za-z0-9_\-]+)\.outputs\.([A-Za-z0-9.\-_]+)\z")]
        private static partial Regex StepOutput();
    }
}
