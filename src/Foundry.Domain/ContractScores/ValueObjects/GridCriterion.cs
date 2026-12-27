namespace Foundry.Domain.ContractScores;

/// <summary>A criterion the grid counts for an audience, and the points it is worth there.</summary>
public sealed record GridCriterion(Criterion Criterion, int Worth)
{
    /// <summary>The points this contract earns on it; none when the contract holds nothing it judges.</summary>
    internal IEnumerable<CriterionPoints> PointsOf(DeclaredContract contract) =>
        Criterion.Judge(contract).Share is var share && share.HasSubject() ? [new CriterionPoints(Criterion.Name.Code, share.Of(Worth))] : [];
}
