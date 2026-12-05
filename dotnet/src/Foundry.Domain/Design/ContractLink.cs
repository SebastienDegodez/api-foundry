using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// One <c>links</c> entry of a success response (E3.4): the operation it leads to and the value it gives each
/// parameter, a runtime expression.
/// </summary>
public sealed record ContractLink(LinkTarget Target, ValueList<LinkParameter> Parameters);
