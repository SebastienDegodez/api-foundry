using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.ContractScores;

/// <summary>Each criterion the grid counts has its words, in both languages: a code alone would reach the page and the agents.</summary>
public class ScoreWordingTest
{
    [Fact]
    public void Each_criterion_of_the_grid_has_a_name_a_reason_what_to_do_and_what_is_checked()
    {
        string[] missing = [.. from language in new[] { Language.English, Language.French }
                               from criterion in ScoringGrid.Families.Keys
                               from key in new[] { $"ui.score.criterion.{criterion}", $"ui.score.why.{criterion}", $"ui.score.improve.{criterion}.one", $"ui.score.expected.{criterion}" }
                               where !MessageBundle.For(language).Has(key)
                               select $"{language.Tag} {key}"];

        Assert.Empty(missing);
    }
}
