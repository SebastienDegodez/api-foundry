using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.Languages;

/// <summary>The Java message files, read as they are: same keys in both languages, and the message format of the files.</summary>
public sealed class MessageBundleTests
{
    [Fact]
    public void BothLanguagesHoldTheSameKeys() =>
        Assert.Equal(MessageBundle.For(Language.English).Keys.Order(StringComparer.Ordinal), MessageBundle.For(Language.French).Keys.Order(StringComparer.Ordinal));

    [Theory]
    [InlineData(1, "1 example pending", "1 exemple en attente")]
    [InlineData(2, "2 examples pending", "2 exemples en attente")]
    public void TheChoiceOfTheFilesPicksTheSingularOrThePlural(int count, string english, string french)
    {
        Assert.Equal(english, MessageBundle.For(Language.English).Text("ApprovalRefused", count));
        Assert.Equal(french, MessageBundle.For(Language.French).Text("ApprovalRefused", count));
    }

    [Fact]
    public void ADoubledQuoteIsOneQuoteAndAnArgumentIsSubstituted() =>
        Assert.Equal("le contrat déclare deux fois l'opération GET /x", MessageBundle.For(Language.French).Text("DuplicateOperation", "GET /x"));

    [Fact]
    public void AnUnknownKeyIsGivenBack() => Assert.Equal("no.such.key", MessageBundle.For(Language.English).Text("no.such.key"));
}
