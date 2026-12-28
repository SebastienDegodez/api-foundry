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
                               from key in new[] { $"ui.score.criterion.{criterion}", $"ui.score.why.{criterion}", $"ui.score.proof.{criterion}", $"ui.score.improve.{criterion}.one", $"ui.score.expected.{criterion}" }
                               where !MessageBundle.For(language).Has(key)
                               select $"{language.Tag} {key}"];

        Assert.Empty(missing);
    }

    // #1020: the page and the agents tell how each criterion is proven; the page of the documentation that cites the proofs is one per language.
    [Theory]
    [InlineData("en", "Usage, without direct proof", "https://sebastiendegodez.github.io/api-foundry.io/references/contract-points-proofs#")]
    [InlineData("fr", "Usage, sans preuve directe", "https://sebastiendegodez.github.io/api-foundry.io/fr/references/contract-points-proofs#")]
    public void Each_criterion_tells_its_proof_and_its_source_unless_it_rests_on_a_usage(string language, string usage, string page)
    {
        var words = MessageBundle.For(Language.PreferredAmong([language]));

        Assert.All(ScoringGrid.Families.Keys, criterion =>
        {
            var source = words.Has($"ui.score.source.{criterion}") ? words.Text($"ui.score.source.{criterion}") : null;
            Assert.Equal(words.Text($"ui.score.proof.{criterion}") == usage, source is null);
            Assert.StartsWith(page, source ?? page, StringComparison.Ordinal);
        });
    }
}
