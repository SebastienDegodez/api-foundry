using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Api.Proposals;

/// <summary>
/// The coverage of a proposal before delivery (E5.2): its operations, how many a nominal and an error example cover, the
/// operations each technique of the Overview covers, each operation's techniques, the scenarios traced and the transitions
/// of the source contract's lifecycles (E3.5).
/// </summary>
internal sealed record CoverageView(
    int OperationCount,
    int WithNominal,
    int WithError,
    IReadOnlyList<CoverageView.TechniqueView> Techniques,
    IReadOnlyList<CoverageView.OperationView> Operations,
    CoverageView.ScenariosView Scenarios,
    TransitionsView Transitions)
{
    /// <summary>The techniques of the Overview, in its order.</summary>
    private static string[] OverviewTechniques() => ["equivalence-partitions", "boundary-values", "nominal", "declared-error", "constraint-negative"];

    /// <summary>A technique and the operations it covers.</summary>
    internal sealed record TechniqueView(string Technique, int Covered);

    /// <summary>An operation, its technique codes and whether an error example covers it.</summary>
    internal sealed record OperationView(string Operation, IReadOnlyList<string> Techniques, bool ErrorCase);

    /// <summary>The scenarios traced to an example that would leave, on those read.</summary>
    internal sealed record ScenariosView(int Traced, int Total);

    public static CoverageView Of(OperationCoverageReportViewModel report, ScenarioTraceReportViewModel scenarios, TransitionCoverage transitions) => new(
        report.OperationCount(),
        report.WithNominal(),
        report.WithError(),
        [.. OverviewTechniques().Select(code => new TechniqueView(code, report.CoveredBy(new TechniqueCode(code))))],
        [.. report.Operations.Select(coverage => new OperationView(coverage.Operation.Value, [.. coverage.Techniques.Select(technique => technique.Value)], coverage.HasError()))],
        new ScenariosView(scenarios.Traced, scenarios.Scenarios),
        TransitionsView.Of(transitions));
}

/// <summary>The transitions of the lifecycles a proposal covers, of those possible, and each one missing.</summary>
internal sealed record TransitionsView(int Covered, int Possible, IReadOnlyList<TransitionsView.MissingView> Missing)
{
    /// <summary>A transition no example covers: its field, from which value to which.</summary>
    internal sealed record MissingView(string Field, string From, string To);

    public static TransitionsView Of(TransitionCoverage coverage) =>
        new(coverage.Covered, coverage.Possible, [.. coverage.Missing.Select(missing => new MissingView(missing.Field, missing.From, missing.To))]);
}

/// <summary>A proposal generated from scenarios, and the coverage of those scenarios.</summary>
internal sealed record ScenarioProposalView(ProposalView Proposal, ScenarioProposalView.ScenarioCoverageView Coverage)
{
    /// <summary>The links of the scenarios, the orphan references and the uncovered scenarios, each written <c>file#name</c>.</summary>
    internal sealed record ScenarioCoverageView(IReadOnlyList<LinkView> Links, IReadOnlyList<string> OrphanReferences, IReadOnlyList<string> UncoveredScenarios)
    {
        public static ScenarioCoverageView Of(ScenarioCoverage coverage) => new(
            [.. coverage.Links.Select(link => new LinkView(link.Scenario().Reference().Text(), link.Operation().Value, link.Origin().Text()))],
            [.. coverage.OrphanReferences().Select(reference => reference.Text())],
            [.. coverage.UncoveredScenarios().Select(reference => reference.Text())]);
    }

    /// <summary>A scenario, the operation it is linked to and the origin of the link.</summary>
    internal sealed record LinkView(string Scenario, string Operation, string Origin);
}
