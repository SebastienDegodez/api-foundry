using Foundry.Domain.ContractScores.Grid;

namespace Foundry.Domain.ContractScores;

/// <summary>The points a contract earned on a criterion, named by its code (<c>described-fields</c>).</summary>
public sealed record CriterionPoints(string Criterion, Points Points);
