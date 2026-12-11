namespace Foundry.Application.Shared.ContractAudits;

/// <summary>An error response an operation is expected to declare and does not: <c>GET /customers/by-siren/{siren}</c>, <c>404</c> (E1.9).</summary>
public sealed record UndeclaredErrorViewModel(string Operation, string Status);
