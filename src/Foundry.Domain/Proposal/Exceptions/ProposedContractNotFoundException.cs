namespace Foundry.Domain.Proposal;

/// <summary>
/// No proposed contract has this identifier in this team space (P-I4, §11 Isolation): one of another team space is
/// indistinguishable from an absent one.
/// </summary>
public sealed class ProposedContractNotFoundException(ProposedContractId id) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ProposedContractNotFound";

    public ProposedContractId Id { get; } = id;
}
