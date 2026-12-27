using Foundry.Api.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.ContractScores.Contract;
using Foundry.Infrastructure.Messages;

namespace Foundry.IntegrationTest.Catalogue;

/// <summary>#1006 AC-03: the example of a criterion is scored alone, by the grid itself: what an agent copies earns the points.</summary>
public sealed class CorrectionExamplesTest
{
    private const string Reason = "ui.score.why.";

    /// <summary>Every criterion of the grid: each has its reason in the words (ScoreWordingTest).</summary>
    public static TheoryData<string> Criteria =>
        [.. MessageBundle.For(Language.English).Keys.Where(key => key.StartsWith(Reason, StringComparison.Ordinal)).Select(key => key[Reason.Length..])];

    [Theory]
    [MemberData(nameof(Criteria))]
    public void The_example_of_a_criterion_leaves_nothing_to_correct_on_it(string criterion)
    {
        var example = CorrectionExamples.Of(criterion);
        Assert.NotNull(example);

        var appraisal = ScoringGrid.Appraise(Read(example));

        Assert.DoesNotContain(criterion, appraisal.Improvements.Select(improvement => improvement.Lack.Criterion));
        Assert.Contains(appraisal.Score.Agents.Criteria.Concat(appraisal.Score.Humans.Criteria), points => points.Criterion == criterion && points.Points.Earned > 0);
    }

    [Fact]
    public void A_criterion_this_Foundry_does_not_know_has_no_example() => Assert.Null(CorrectionExamples.Of("later-criterion"));

    /// <summary>The example, with what every contract writes when it leaves it out.</summary>
    private static ContractToScore Read(string example)
    {
        (string Key, string Line)[] always = [("openapi:", "openapi: 3.0.3\n"), ("info:", "info: { title: Claims API, version: '1.0' }\n"), ("paths:", "paths: {}\n")];
        var lines = example.Split('\n');
        var contract = string.Concat(always.Where(one => !lines.Any(line => line.StartsWith(one.Key, StringComparison.Ordinal))).Select(one => one.Line)) + example;
        return Assert.IsType<ContractToScore>(new OpenApiContractReadings(new ContractExpectationsReads(ContractAuditsModule.Outlines())).Read(contract, TestContext.Current.CancellationToken));
    }
}
