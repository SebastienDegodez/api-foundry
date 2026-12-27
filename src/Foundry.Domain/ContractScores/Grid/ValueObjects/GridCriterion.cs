namespace Foundry.Domain.ContractScores.Grid;

/// <summary>A criterion the grid counts for an audience, and the points it is worth there.</summary>
public sealed record GridCriterion(CriterionName Criterion, int Worth)
{
    /// <summary>The points this contract earns on it; none when the contract holds nothing it judges.</summary>
    internal IEnumerable<CriterionPoints> PointsOf(JudgedContract contract) =>
        contract.On(Criterion).Share is var share && share.HasSubject() ? [new CriterionPoints(Criterion.Code, share.Of(Worth))] : [];
}
