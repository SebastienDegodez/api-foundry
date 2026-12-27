namespace Foundry.Domain.Design;

/// <summary>
/// The examples Foundry designs for the steps of an existing Arazzo in one request (E3.8): the nominal exchange of the
/// operation with the step's propagated values and criteria set, technique <c>arazzo</c>, named <c>arazzo &lt;workflowId&gt;
/// &lt;stepId&gt;</c> (<c>-2</c>… when the operation already holds that name). An example designed earlier that holds the
/// same values is given again, never designed twice. A design whose body answers another value than a criterion asks (the
/// contract does not accept it) is flagged <c>CriterionOutsideContract</c>; one that does not hold the propagated values,
/// or that takes the path values of a named or kept example (Microcks would not tell them apart, PRD §5: a parameter the team
/// gives its only value, or for which Foundry can write no other value its schema accepts), <c>NoCoherentExample</c>.
/// </summary>
internal sealed class DesignedExamples
{
    private static readonly ExampleLabel Label = ExampleLabel.Of(Technique.Arazzo);

    private readonly DesignInputs inputs;
    private readonly List<Example> examples = [];

    internal DesignedExamples(RestContract contract, ValueResolution resolution)
    {
        inputs = new DesignInputs(contract, resolution.Alone());
    }

    /// <summary>
    /// The example given to a step on this operation: an example designed earlier that holds the requirements, else a new
    /// one, else the flag that says why none can be.
    /// </summary>
    internal IStepOutcome Give(WorkflowOperation operation, string name, StepRequirements requirements)
    {
        var earlier = Earlier(operation).Select(DesignedScalars.Of).FirstOrDefault(requirements.HeldBy);
        if (earlier is not null)
        {
            return Given(operation, earlier, requirements);
        }

        var found = inputs.Contract.Operation(operation.Key);
        var trial = inputs.Resolution.Trial();
        var designed = found is { } contract ? Identified(contract, Unique(operation, name), requirements, trial) : null;
        if (designed is null)
        {
            return new FlaggedStep(StepFlag.NoExample, operation.Key.Value);
        }

        var scalars = DesignedScalars.Of(designed);
        if (requirements.RefusedBy(scalars) is { } refused)
        {
            return new FlaggedStep(StepFlag.CriterionOutsideContract, refused);
        }

        if (!requirements.HeldBy(scalars) || DispatchedElsewhere(operation, scalars))
        {
            return new FlaggedStep(StepFlag.NoCoherentExample, operation.Key.Value);
        }

        inputs.Resolution.Adopt(trial);
        examples.Add(designed);
        return Given(operation, scalars, requirements);
    }

    /// <summary>
    /// The path parameter values the named examples of each operation take, taken before any design: a new example draws
    /// another (<c>ORD-0-2</c>) rather than one Microcks would serve for a named example (PRD §5).
    /// </summary>
    internal void Reserve(WorkflowOperations operations)
    {
        foreach (var operation in operations.Operations)
        {
            Reserved(operation);
        }
    }

    private void Reserved(WorkflowOperation operation)
    {
        if (inputs.Contract.Operation(operation.Key) is not { } contract)
        {
            return;
        }

        foreach (var declared in operation.Parameters().Where(parameter => parameter.Place == ParameterPlace.Path))
        {
            ReservedParameter(operation, contract, declared);
        }
    }

    private void ReservedParameter(WorkflowOperation operation, ContractOperation contract, DeclaredParameter declared)
    {
        if (contract.Specification.Request.Parameters.Schema(declared.Name) is not { } schema)
        {
            return;
        }

        var values = operation.Examples().Select(example => example.Scalars.Parameters.GetValueOrDefault(declared.Name)).OfType<string>();
        foreach (var value in values)
        {
            inputs.Resolution.Take(
                new ValueField(operation.Key, ValuePath.Parameter(declared.Name), declared.Name, schema, null),
                ScenarioCell.Json(schema, value));
        }
    }

    /// <summary>
    /// The design; when the operation's path ends with an identifier no requirement sets, nor a criterion on the body's
    /// <c>id</c> (<c>GET /orders/{orderId}</c>), designed again with the value it drew, origin and all, on that identifier
    /// and on the body's <c>id</c>, so that the body answers the resource the request names. Only what the workflow writes
    /// is traced to it (<c>arazzo &lt;expression&gt;</c>).
    /// </summary>
    private static Example? Identified(ContractOperation operation, string name, StepRequirements requirements, ValueResolution trial)
    {
        var first = Design(operation, name, requirements, trial.Trial());
        var drawn = Drawn(operation, requirements, first);
        return Design(operation, name, requirements, drawn is null ? trial : trial.With(drawn));
    }

    private static DrawnIdentifier? Drawn(ContractOperation operation, StepRequirements requirements, Example? first)
    {
        var parameter = PropagatedValues.IdentifierOf(operation.Operation);
        var open = parameter is not null
            && requirements.Values.All(value => value.Parameter != parameter)
            && requirements.Criteria.All(criterion => criterion.Field != "id");
        var trace = open && first is not null
            ? first.Values().Values.FirstOrDefault(candidate => candidate.Path.Equals(ValuePath.Parameter(parameter!)))
            : null;
        return trace is null ? null : new DrawnIdentifier(parameter!, trace.Resolved);
    }

    /// <summary>
    /// Whether Microcks would serve another example for the same request: one of the operation, named in the contract or
    /// kept earlier, takes the same value at each path parameter it dispatches on (PRD §5). A path value is drawn apart
    /// from theirs, but a parameter for which Foundry can write no other value, or that the team gives, keeps the one they took.
    /// </summary>
    private bool DispatchedElsewhere(WorkflowOperation operation, NamedExample designed)
    {
        var keys = operation.Parameters().Where(declared => declared.Place == ParameterPlace.Path).Select(declared => declared.Name).ToList();
        var others = operation.Examples().Concat(Earlier(operation).Select(DesignedScalars.Of));
        return keys.Count > 0
            && others.Any(other => keys.All(key => string.Equals(
                other.Scalars.Parameters.GetValueOrDefault(key),
                designed.Scalars.Parameters.GetValueOrDefault(key))));
    }

    private IEnumerable<Example> Earlier(WorkflowOperation operation) =>
        examples.Where(example => example.Operation().Equals(operation.Key));

    internal ExampleSet Examples() => new(examples);

    /// <summary>
    /// The nominal exchange with the requirements set, designed with a trial resolution: the path values it takes are kept
    /// only with the example.
    /// </summary>
    private static Example? Design(ContractOperation operation, string name, StepRequirements requirements, ValueResolution resolution)
    {
        ExampleValues values = new(operation.Operation, resolution.With(requirements.Source()));
        return operation.Specification.NominalExchange(values) is { } exchange
            ? new Example(new ExampleKey(operation.Operation, new ExampleName(name)), Label, exchange, values.Traces())
            : null;
    }

    /// <summary>The name, <c>-2</c>, <c>-3</c>… when the operation already holds it.</summary>
    private string Unique(WorkflowOperation operation, string name)
    {
        var taken = operation.Examples().Select(example => example.Name).Concat(Earlier(operation).Select(example => example.Name())).ToHashSet();
        // Stryker disable once Linq : int.MaxValue ranks for a finite set of names, First never runs out
        return Enumerable.Range(1, int.MaxValue).Select(rank => rank == 1 ? name : name + "-" + rank)
            .First(candidate => !taken.Contains(candidate));
    }

    private static GivenExample Given(WorkflowOperation operation, NamedExample example, StepRequirements requirements) =>
        new(new ChosenExample(operation, example), new ExampleProvenance(ExampleReuse.Designed, requirements.Values));

    /// <summary>The contract an example is designed from and the generation's resolution.</summary>
    private sealed record DesignInputs(RestContract Contract, ValueResolution Resolution);
}
