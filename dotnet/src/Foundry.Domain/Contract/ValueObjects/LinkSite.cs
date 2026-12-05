using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The response a link joins: its operation, as the contract writes it (<c>POST /orders</c>), and its status (<c>201</c>).</summary>
public sealed record LinkSite(OperationKey Operation, string Status);
