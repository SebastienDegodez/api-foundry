using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The text of a contract, and the same text with every character of its comments hidden, where a passage is looked for.</summary>
public sealed record ContractWords(string Text, string Searched)
{
    public ContractRevision RevisedBy(ValueList<ContractEdit> edits)
    {
        _ = (edits, Searched);
        return new(Text);
    }
}
