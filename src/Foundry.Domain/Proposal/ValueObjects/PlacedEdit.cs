namespace Foundry.Domain.Proposal;

/// <summary>An edit, and where its passage starts in the contract.</summary>
public sealed record PlacedEdit(int Start, ContractEdit Edit)
{
    internal int End => Start + Edit.Before.Length;

    /// <summary>This text from there to there, in which the edit stands, once changed.</summary>
    internal string AppliedTo(string text, int from, int to) => text[from..Start] + Edit.After + text[End..to];
}
