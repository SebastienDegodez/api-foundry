using Foundry.Domain.ContractScores.Contract;

namespace Foundry.Domain.ContractScores.Grid;

/// <summary>
/// What the criteria of a family tell: whether a contract is understood, called without surprise, what to do after an error,
/// how one acts safely, when to leave it, and what a contract gives beyond the minimum.
/// </summary>
public enum CriterionFamily
{
    Understand,
    Call,
    Recover,
    Secure,
    Follow,
    Bonus,
}

/// <summary>The name of a criterion: its code (<c>described-fields</c>), which never changes once published, and its family.</summary>
public sealed record CriterionName(string Code, CriterionFamily Family);

/// <summary>A criterion of the grid: its name, and what it finds in a contract.</summary>
public sealed record Criterion(CriterionName Name, Func<DeclaredContract, Judgement> Judge);
