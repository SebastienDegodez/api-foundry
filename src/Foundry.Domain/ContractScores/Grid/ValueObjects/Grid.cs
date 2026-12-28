using Foundry.Domain.ContractScores.Contract;

namespace Foundry.Domain.ContractScores.Grid;

/// <summary>The grid of one sort of contract: its criteria, and what each audience counts of them.</summary>
public sealed record Grid<TDeclared>(IReadOnlyList<Criterion<TDeclared>> Criteria, GridAudiences Audiences)
    where TDeclared : IDeclaredContract
{
    /// <summary>
    /// The score of this contract, and what to do to improve it: each criterion that finds something lacking, with the points it
    /// brings alone, the ones that bring the most first and, for as many points, those with the fewest places to correct. A
    /// criterion with nothing to judge is left out.
    /// </summary>
    internal ContractAppraisal Appraise(TDeclared declared, bool hasBrokenReference, GridRelease release)
    {
        var judged = new JudgedContract(Criteria.ToDictionary(criterion => criterion.Name.Code, criterion => criterion.Judge(declared)), hasBrokenReference);
        var score = new ContractScore(Audiences.Agents.Score(judged, release, ReadinessScale.Agents), Audiences.Humans.Score(judged, release, ReadinessScale.Humans));
        return new ContractAppraisal(score, new ContractAdvice(
        [
            .. from criterion in Audiences.Counted()
               where release.Holds(criterion.Code)
               let judgement = judged.On(criterion)
               where judgement.LacksSomething()
               let gain = new PointsToGain(score.Agents.LeftOn(criterion.Code), score.Humans.LeftOn(criterion.Code))
               let places = LackingPlaces.Of(judgement.Unmet)
               orderby gain.Total() descending, places.Count
               select new Improvement(new Lack(criterion.Code, places), gain),
        ], []));
    }
}

/// <summary>What a grid counts for the agents and for the humans.</summary>
public sealed record GridAudiences(AudienceGrid Agents, AudienceGrid Humans)
{
    /// <summary>Every criterion that one of them counts, those of the agents first.</summary>
    internal IEnumerable<CriterionName> Counted() => Agents.Criteria.Concat(Humans.Criteria).Select(counted => counted.Criterion).Distinct();
}
