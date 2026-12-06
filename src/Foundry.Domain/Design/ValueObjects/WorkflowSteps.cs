using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The steps of a workflow, in scenario order.</summary>
public sealed record WorkflowSteps(ValueList<ComposedStep> Steps)
{
    /// <summary>The outputs a grounded step gives the later steps, by name, in the order they are first taken.</summary>
    public IReadOnlyList<LinkedOutput> Outputs(StepId producer)
    {
        var outputs = new OrderedDictionary<string, LinkedOutput>();
        var taken = Grounded().SelectMany(step => step.Wiring.Inputs.Inputs).Select(input => input.Output)
            .Where(output => output.Producer().Equals(producer));
        foreach (var output in taken)
        {
            outputs.TryAdd(output.Name(), output);
        }

        return [.. outputs.Values];
    }

    /// <summary>
    /// The identifiers its steps give each other through links of that origin: the operation of the producing step and
    /// that of the consuming one.
    /// </summary>
    public IReadOnlyList<StepChain> Chains(LinkSource origin)
    {
        var grounded = new OrderedDictionary<StepId, GroundedStep>();
        foreach (var step in Grounded())
        {
            grounded[step.Call.Id] = step;
        }

        return grounded.Values
            .SelectMany(step => step.Wiring.Inputs.Inputs.Where(input => input.Output.Origin() == origin)
                .Select(input => new StepChain(
                    grounded[input.Output.Producer()].Call.Example.Operation.Key,
                    step.Call.Example.Operation.Key)))
            .ToList();
    }

    /// <summary>Built when it has steps and every one is grounded.</summary>
    public bool Built() => Steps.Count > 0 && Steps.All(step => step.Verdict is GroundedStep);

    private IEnumerable<GroundedStep> Grounded() => Steps.Select(step => step.Verdict).OfType<GroundedStep>();
}
