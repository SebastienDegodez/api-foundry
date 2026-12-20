using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;
using Microsoft.Extensions.Time.Testing;
using Reqnroll;

// Bindings of generator-proof.feature: the generator the « SDK » tab reads (EP-004-S03, FR-404), at the use-case level.
// ReadClientGeneratorUseCase reads the version Foundry pins (the real PinnedKiota) and the record of the last proof the CI
// published, read by the real PublishedKiotaProof from the record written here, as the job writes it. The proof itself,
// Kiota and Microcks, is Foundry.IntegrationTest (ClientGeneration/KiotaProofTests).

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "generator-proof")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class GeneratorProofSteps
{
    private readonly FakeTimeProvider clock = new();
    private TimeSpan staleAfter;
    private string? record;
    private ClientGeneratorViewModel? read;

    private static string Pinned => new PinnedKiota().Generator().Version.Value;

    [Given(@"^Foundry épingle Kiota et le seuil d'ancienneté du portail est de (\d+) jours$")]
    public void FoundryPinsKiota(int days) => staleAfter = TimeSpan.FromDays(days);

    [Given(@"^la preuve de la version épinglée a réussi le (.+) sur ([\w.-]+) avec (\d+) exemples vérifiés$")]
    public void ThePinnedVersionWasProved(string day, string contract, int examples) => record = Record(Pinned, day, contract, examples);

    [Given(@"^la preuve de Kiota ([\d.]+) a réussi le (.+) sur ([\w.-]+) avec (\d+) exemples vérifiés$")]
    public void AnotherVersionWasProved(string version, string day, string contract, int examples) => record = Record(version, day, contract, examples);

    [Given(@"^aucune preuve n'a encore été publiée$")]
    public void NoProofYet() => record = null;

    [When(@"^Karim lit le générateur de l'onglet « SDK » le (.+)$")]
    public void KarimReadsTheGenerator(string day)
    {
        clock.SetUtcNow(Instant(day));
        var proofs = new PublishedKiotaProof(() => record is null ? null : new MemoryStream(System.Text.Encoding.UTF8.GetBytes(record)));
        read = new ReadClientGeneratorUseCase(new PinnedKiota(), proofs, staleAfter, clock).Handle(new ReadClientGeneratorQuery());
    }

    [Then(@"^le générateur est « ([^»]+) » à sa version épinglée$")]
    public void TheGeneratorIs(string generator) => Assert.Equal((generator, Pinned), (read!.Generator, read.Version));

    [Then(@"^il est éprouvé le (.+) sur ([\w.-]+) avec (\d+) exemples vérifiés, preuve récente$")]
    public void ItWasProved(string day, string contract, int examples) =>
        Assert.Equal(new GeneratorProofViewModel(Instant(day), contract, examples, false), read!.Proof);

    [Then(@"^aucune preuve n'est montrée$")]
    public void NoProofIsShown() => Assert.Null(read!.Proof);

    [Then(@"^la preuve est (récente|ancienne)$")]
    public void TheProofIs(string state) => Assert.Equal(state == "ancienne", read!.Proof!.Stale);

    private static string Record(string version, string day, string contract, int examples) =>
        $$"""{"generator": "Kiota", "version": "{{version}}", "provedAt": "{{Instant(day):yyyy-MM-dd'T'HH:mm:ss'Z'}}", "contract": "{{contract}}", "examples": {{examples}}}""";

    private static DateTimeOffset Instant(string day) =>
        DateTimeOffset.ParseExact(day, "yyyy-MM-dd 'à' HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
