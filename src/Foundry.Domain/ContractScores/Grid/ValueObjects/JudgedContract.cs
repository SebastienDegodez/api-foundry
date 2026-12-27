using Foundry.Domain.ContractScores.Contract;

namespace Foundry.Domain.ContractScores.Grid;

/// <summary>A contract once judged: what each criterion of the grid finds in it, by its code, each found once, and whether one of its references leads to nothing.</summary>
public sealed record JudgedContract(IReadOnlyDictionary<string, Judgement> Judgements, bool HasBrokenReference)
{
    internal Judgement On(Criterion criterion) => Judgements[criterion.Name.Code];
}
