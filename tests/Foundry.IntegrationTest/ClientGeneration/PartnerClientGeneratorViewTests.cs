using System.Text.Json;
using Foundry.Api.Catalogue;
using Foundry.Application.ClientGeneration;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>What « Vos outils » is told of the generator (EP-006-S10, AC-04): the languages proven alone, and no proof.</summary>
public sealed class PartnerClientGeneratorViewTests
{
    [Fact]
    public void A_partner_is_given_the_languages_proven_alone_and_nothing_of_the_proofs()
    {
        var proof = new GeneratorProofViewModel(DateTimeOffset.UnixEpoch, "acme-ledger-internal", 12, Stale: false);
        var commands = new ClientCommandsViewModel("foundry client generate {api} --lang csharp", "foundry client generate {api} --ops {operation} --lang csharp");
        var view = PartnerClientGeneratorView.Of(new ClientGeneratorViewModel("Kiota", "1.40.0",
        [
            new ClientLanguageViewModel("csharp", [new ClientPackage("Microsoft.Kiota.Bundle", "2.2.0")]) { Proof = proof, Commands = commands },
            new ClientLanguageViewModel("java", [new ClientPackage("microsoft-kiota-bundle", "1.9.0")]),
        ]));

        var language = Assert.Single(view.Languages);
        Assert.Equal(("csharp", commands, "Microsoft.Kiota.Bundle"), (language.Language, language.Commands, Assert.Single(language.Packages).Name));
        Assert.DoesNotContain("acme-ledger-internal", JsonSerializer.Serialize(view), StringComparison.Ordinal);
    }
}
