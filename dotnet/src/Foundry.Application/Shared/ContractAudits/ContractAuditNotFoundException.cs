namespace Foundry.Application.Shared.ContractAudits;

/// <summary>Refusal: the team space has no audit of this contract: never audited, or not its to see (§11 Isolation).</summary>
public sealed class ContractAuditNotFoundException(string contract) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ContractAuditNotFound";

    /// <summary>The key of the contract as asked: <c>git:contracts/order-api.yaml</c>.</summary>
    public string Contract { get; } = contract;
}
