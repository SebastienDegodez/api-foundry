namespace Foundry.Domain.Design;

/// <summary>What a contract offers a workflow and the links of the other sources (E3.2, E3.4): the team's dictionary and the traffic.</summary>
public sealed record LinkedContract(WorkflowContract Contract, ProducerLinks Added)
{
    internal WorkflowOperations Operations() => Contract.Operations;

    /// <summary>The links of that operation in the order a step tries them: the contract's, then the team's, then those deduced from traffic.</summary>
    internal IEnumerable<TracedLink> Links(WorkflowOperation producer) =>
        producer.Links().Select(link => new TracedLink(link, LinkSource.Contract)).Concat(Added.Of(producer.Key));
}
