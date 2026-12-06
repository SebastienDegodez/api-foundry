using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The <c>links</c> of a success response, in contract order.</summary>
public sealed record ContractLinks(ValueList<ContractLink> Links);
