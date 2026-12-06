namespace Foundry.Domain.Proposal;

/// <summary>Typed identifier of a proposal, created by the caller (E1.5).</summary>
public sealed record ProposalId(string Value)
{
    private const int ShortLength = 8;

    internal string ShortForm()
    {
        string letters = string.Concat(Value.Where(char.IsAsciiLetterOrDigit));
        return letters[..Math.Min(ShortLength, letters.Length)];
    }
}
