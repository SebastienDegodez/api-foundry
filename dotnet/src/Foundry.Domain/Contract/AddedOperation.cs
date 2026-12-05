using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// What an operation added to a contract declares (E2.13): its path parameters, each a required <c>string</c>, and its
/// one response.
/// </summary>
public sealed record AddedOperation(ValueList<string> Parameters, AddedResponse Response);
