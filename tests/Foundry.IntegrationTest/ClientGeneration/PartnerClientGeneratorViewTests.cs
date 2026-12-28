using System.Text.Json;
using Foundry.Api.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>What « Vos outils » is told of the generator (EP-006-S10, AC-04): each language, whether it is proved, and no proof.</summary>
public sealed class PartnerClientGeneratorViewTests
{
    [Fact]
    public void A_partner_is_given_every_language_and_told_whether_it_is_proved_nothing_of_the_proofs()
    {
        var proof = new GeneratorProofViewModel(DateTimeOffset.UnixEpoch, "acme-ledger-internal", 12, Stale: false);
        var view = PartnerClientGeneratorView.Of(new ClientGeneratorViewModel("Kiota", "1.40.0",
        [
            new ClientLanguageViewModel("csharp", ClientMaturity.Stable, [new ClientPackage("Microsoft.Kiota.Bundle", "2.2.0")], CommandsOf("csharp")) { Proof = proof },
            new ClientLanguageViewModel("dart", ClientMaturity.Experimental, [new ClientPackage("microsoft_kiota_bundle", "0.1.2")], CommandsOf("dart")),
        ]));

        Assert.Equal(
            [("csharp", ClientMaturity.Stable, true, CommandsOf("csharp")), ("dart", ClientMaturity.Experimental, false, CommandsOf("dart"))],
            view.Languages.Select(language => (language.Language, language.Maturity, language.Proved, language.Commands)));
        Assert.Equal(["Microsoft.Kiota.Bundle", "microsoft_kiota_bundle"], view.Languages.Select(language => Assert.Single(language.Packages).Name));
        Assert.DoesNotContain("acme-ledger-internal", JsonSerializer.Serialize(view), StringComparison.Ordinal);
    }

    private static ClientCommandsViewModel CommandsOf(string language) =>
        new("foundry client generate {api} --lang " + language, "foundry client generate {api} --ops {operation} --lang " + language);
}
