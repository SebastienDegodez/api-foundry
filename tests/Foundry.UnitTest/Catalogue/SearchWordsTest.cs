using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The words of a name for the search of the catalogue (EP-001-S05, Q1): a sweep of the cuts the rule decides, at the signs
/// and at the capitals, without accents nor case, that the scenarios meet one or two at a time (combinatorial economy).
/// </summary>
public sealed class SearchWordsTest
{
    [Theory]
    [InlineData("refundId", "refund id")]
    [InlineData("acme-payments", "acme payments")]
    [InlineData("refunds.create", "refunds create")]
    [InlineData("snake_case_name", "snake case name")]
    [InlineData("GET /refunds/{refundId}", "get refunds refund id")]
    [InlineData("items[].sku", "items sku")]
    [InlineData("HTTPStatus", "http status")]
    [InlineData("codeAntiFraudeR12", "code anti fraude r12")]
    [InlineData("ID", "id")]
    [InlineData("v2Orders", "v2 orders")]
    [InlineData("RÉFUND", "refund")]
    [InlineData("Écoute naïve", "ecoute naive")]
    [InlineData("payments", "payments")]
    public void A_name_is_cut_into_words_at_its_signs_and_its_capitals_without_accents_nor_case(string name, string words) =>
        Assert.Equal(words.Split(' '), SearchWords.Of(name).Words);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("-./_")]
    public void A_text_of_no_letter_nor_digit_has_no_word(string text) => Assert.True(SearchWords.Of(text).IsBlank());

    [Fact]
    public void A_text_of_a_word_is_not_blank() => Assert.False(SearchWords.Of("x").IsBlank());

    [Theory]
    [InlineData("refundId", "Refund ID", true)]
    [InlineData("refunds", "refunds", true)]
    [InlineData("acme-refunds", "refunds", false)]
    [InlineData("refunds.get", "refunds", false)]
    public void A_name_is_exactly_the_text_typed_when_both_have_the_same_words(string name, string typed, bool exactly) =>
        Assert.Equal(exactly, SearchWords.Of(name).IsExactly(SearchWords.Of(typed)));
}
