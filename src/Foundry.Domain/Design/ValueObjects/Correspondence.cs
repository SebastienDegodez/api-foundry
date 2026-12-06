namespace Foundry.Domain.Design;

/// <summary>
/// One name that binds a flow to an API, and the rule it comes from (E2.4): <c>microcks-label</c> <c>orders-svc</c>.
/// </summary>
public sealed record Correspondence(BindingRule Rule, FlowName Name);
