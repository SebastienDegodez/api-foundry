namespace Foundry.Domain.Proposal;

/// <summary>Refusal of a decision on a proposed contract already accepted or rejected (E1.13): a decision is final.</summary>
public sealed class ProposedContractAlreadyDecidedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ProposedContractAlreadyDecided";
}
