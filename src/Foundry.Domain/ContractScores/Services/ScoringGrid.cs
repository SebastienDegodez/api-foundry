namespace Foundry.Domain.ContractScores;

/// <summary>
/// The grid every contract is scored with: one for the whole instance, no team changes it. Each criterion, its reason and its
/// proof are in <c>docs/domain/event-model/contract-score/grid.md</c>. A change of a criterion or of its worth takes a new
/// <see cref="Version"/>, so that every contract is scored again.
/// </summary>
public static class ScoringGrid
{
    /// <summary>The version of the grid a score is kept with.</summary>
    public const int Version = 1;

    private static readonly Criterion PermittedValues = new("permitted-values", contract => contract.Exchanges.Fields.Precise());
    private static readonly Criterion DescribedFields = new("described-fields", contract => contract.Exchanges.Fields.Described());
    private static readonly Criterion DescribedOperations = new("described-operations", contract => contract.Wording.Operations.Described());
    private static readonly Criterion ConformingExamples = new("conforming-examples", contract => contract.Exchanges.Contents.Exemplified());
    private static readonly Criterion UniqueIdentifiers = new("unique-identifiers", contract => contract.Wording.Operations.Identified());
    private static readonly Criterion Presentation = new("presentation", contract => contract.Wording.Presented());

    private static readonly GridCriterion[] Agents =
    [
        new(PermittedValues, 15),
        new(DescribedFields, 15),
        new(DescribedOperations, 10),
        new(ConformingExamples, 10),
        new(UniqueIdentifiers, 5),
    ];

    private static readonly GridCriterion[] Humans =
    [
        new(ConformingExamples, 20),
        new(DescribedOperations, 15),
        new(DescribedFields, 15),
        new(Presentation, 10),
    ];

    /// <summary>The score of this contract, for the agents and for the humans.</summary>
    public static ContractScore Score(ContractToScore contract) => new(ScoreOf(Agents, contract), ScoreOf(Humans, contract));

    private static AudienceScore ScoreOf(IEnumerable<GridCriterion> criteria, ContractToScore contract) =>
        new([.. criteria.SelectMany(criterion => criterion.PointsOf(contract))]);
}
