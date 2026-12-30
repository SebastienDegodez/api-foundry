namespace Foundry.Domain.Design;

/// <summary>
/// What binds a flow to an API, and the rule it comes from (E2.4): <c>microcks-label</c> <c>orders-svc</c>, or a service,
/// a host and a version that must all match.
/// </summary>
public sealed record Correspondence(BindingRule Rule, FlowIdentity Flow)
{
    /// <summary>A name that binds a flow alone, whatever its host and its version.</summary>
    public Correspondence(BindingRule rule, FlowName name)
        : this(rule, FlowIdentity.Named(name))
    {
    }
}
