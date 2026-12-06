using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The links deduced from the <c>Location</c> headers the traffic shows, one per operation and target, in the order their
/// first call arrived (E3.4).
/// </summary>
public sealed record DeducedLinks(ValueList<DeducedLink> Links)
{
    /// <summary>As links a step may chain, of origin <c>location</c>.</summary>
    public ProducerLinks AsProducerLinks() => new(Links.Select(deduced => deduced.Link).ToValueList());

    /// <summary>
    /// Those a built workflow chains (E3.7): an input of one of its steps fed through a link of origin <c>location</c> from
    /// the link's operation to its target.
    /// </summary>
    public IReadOnlyList<DeducedLink> ChainedIn(IReadOnlyList<ScenarioWorkflow> workflows)
    {
        var chains = workflows.Where(workflow => workflow.Built())
            .SelectMany(workflow => workflow.Steps.Chains(LinkSource.Location)).ToHashSet();
        return Links
            .Where(deduced => deduced.Link.Link.Link.Target.Operation is { } target
                && chains.Contains(new StepChain(deduced.Link.Operation, target)))
            .ToList();
    }
}
