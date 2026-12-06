using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The links the contract does not write, from the team's dictionary or deduced from the traffic (E3.4).</summary>
public sealed record ProducerLinks(ValueList<ProducerLink> Links)
{
    public static ProducerLinks None() => new([]);

    /// <summary>These links, then those.</summary>
    public ProducerLinks And(ProducerLinks others) => new(Links.Concat(others.Links).ToValueList());

    /// <summary>The links of that operation, the team's before those deduced from traffic, each source in its own order.</summary>
    internal IEnumerable<TracedLink> Of(OperationKey operation) =>
        Links.Where(link => link.Operation.Equals(operation)).Select(link => link.Link).OrderBy(link => link.Origin);
}
