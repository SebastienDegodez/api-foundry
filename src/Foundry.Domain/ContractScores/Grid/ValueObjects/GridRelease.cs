namespace Foundry.Domain.ContractScores.Grid;

/// <summary>What a version of the grid holds, by code: its criteria and its limits. A contract is scored by an older one to tell its own change from that of the grid.</summary>
public sealed record GridRelease(IReadOnlySet<string> Codes)
{
    internal bool Holds(string code) => Codes.Contains(code);
}
