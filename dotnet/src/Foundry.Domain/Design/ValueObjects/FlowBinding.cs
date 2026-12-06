using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The API a flow is bound to, and the rule that bound it (E2.4).</summary>
public sealed record FlowBinding(ApiIdentity Api, BindingRule Rule);
