namespace Foundry.Domain.ContractScores;

/// <summary>A criterion of the grid: its code, which never changes once published, and what it finds in a contract.</summary>
public sealed record Criterion(string Code, Func<ContractToScore, Share> Judge);

/// <summary>A criterion the grid counts for an audience, and the points it is worth there.</summary>
public sealed record GridCriterion(Criterion Criterion, int Worth)
{
    /// <summary>The points this contract earns on it; none when the contract holds nothing it judges.</summary>
    internal IEnumerable<CriterionPoints> PointsOf(ContractToScore contract) =>
        Criterion.Judge(contract) is var share && share.HasSubject() ? [new CriterionPoints(Criterion.Code, share.Of(Worth))] : [];
}
