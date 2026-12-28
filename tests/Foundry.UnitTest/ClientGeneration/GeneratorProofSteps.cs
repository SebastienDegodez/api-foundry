using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;
using Microsoft.Extensions.Time.Testing;
using Reqnroll;

// Bindings of generator-proof.feature: the generator the « SDK » tab reads (EP-004-S03, FR-404), at the use-case level.
// ReadClientGeneratorUseCase reads the version Foundry pins (the real PinnedKiota) and the record of the last proof the CI
// published in each language, read by the real PublishedKiotaProof from the records written here, as the jobs write them. The
// proofs themselves, Kiota and Microcks, are Foundry.IntegrationTest (ClientGeneration/KiotaProofTests).

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "generator-proof")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class GeneratorProofSteps
{
    private readonly FakeTimeProvider clock = new();
    private TimeSpan staleAfter;
    private readonly Dictionary<string, string> records = [];
    private ClientGeneratorViewModel? read;
    private string chosen = ClientLanguage.CSharp.Value;

    private static string Pinned => new PinnedKiota().Generator().Version.Value;

    [Given(@"^Foundry épingle Kiota et le seuil d'ancienneté du portail est de (\d+) jours$")]
    public void FoundryPinsKiota(int days) => staleAfter = TimeSpan.FromDays(days);

    [Given(@"^la preuve de la version épinglée a réussi le (.+) sur ([\w.-]+) avec (\d+) exemples vérifiés$")]
    public void ThePinnedVersionWasProved(string day, string contract, int examples) => ThePinnedVersionWasProvedIn("csharp", day, contract, examples);

    [Given(@"^la preuve de la version épinglée a réussi en « ([^»]+) » le (.+) sur ([\w.-]+) avec (\d+) exemples vérifiés$")]
    public void ThePinnedVersionWasProvedIn(string language, string day, string contract, int examples) => records[language] = Record(language, Pinned, day, contract, examples);

    [Given(@"^la preuve de Kiota ([\d.]+) a réussi le (.+) sur ([\w.-]+) avec (\d+) exemples vérifiés$")]
    public void AnotherVersionWasProved(string version, string day, string contract, int examples) => AnotherVersionWasProvedIn(version, "csharp", day, contract, examples);

    [Given(@"^la preuve de Kiota ([\d.]+) a réussi en « ([^»]+) » le (.+) sur ([\w.-]+) avec (\d+) exemples vérifiés$")]
    public void AnotherVersionWasProvedIn(string version, string language, string day, string contract, int examples) => records[language] = Record(language, version, day, contract, examples);

    [Given(@"^aucune preuve n'a encore été publiée$")]
    public void NoProofYet() => records.Clear();

    [Given(@"^aucune preuve n'a été publiée en « ([^»]+) »$")]
    public void NoProofIn(string language) => records.Remove(language);

    [Given(@"^la preuve publiée est illisible en « ([^»]+) »$")]
    public void AnUnreadableProofIn(string language) => records[language] = "<<<<<<< HEAD";

    [Given(@"^la preuve publiée est celle d'un autre langage en « ([^»]+) »$")]
    public void TheProofOfAnotherLanguageIn(string language) => records[language] = records["csharp"];

    [When(@"^Karim lit le générateur de l'onglet « SDK » le (.+)$")]
    public void KarimReadsTheGenerator(string day)
    {
        clock.SetUtcNow(Instant(day));
        var proofs = new PublishedKiotaProof(language => records.TryGetValue(language.Value, out var record) ? new MemoryStream(System.Text.Encoding.UTF8.GetBytes(record)) : null);
        read = new ReadClientGeneratorUseCase(new PinnedKiota(), proofs, OfferedLanguages.All, staleAfter, clock).Handle(new ReadClientGeneratorQuery());
    }

    [Then(@"^le générateur est « ([^»]+) » à sa version épinglée$")]
    public void TheGeneratorIs(string generator) => Assert.Equal((generator, Pinned), (read!.Generator, read.Version));

    [Then(@"^il est éprouvé le (.+) sur ([\w.-]+) avec (\d+) exemples vérifiés, preuve récente$")]
    public void ItWasProved(string day, string contract, int examples) =>
        Assert.Equal(new GeneratorProofViewModel(Instant(day), contract, examples, false), In("csharp").Proof);

    [Then(@"^aucune preuve n'est montrée$")]
    public void NoProofIsShown() => Assert.All(read!.Languages, language => Assert.Null(language.Proof));

    [Then(@"^la preuve est (récente|ancienne)$")]
    public void TheProofIs(string state) => Assert.Equal(state == "ancienne", In("csharp").Proof!.Stale);

    [Then(@"^les langages sont « ([^»]+) »$")]
    public void TheLanguagesAre(string languages) => Assert.Equal(languages, string.Join(", ", read!.Languages.Select(language => language.Language)));

    [Then(@"^« ([^»]+) » est non éprouvé, avec sa commande$")]
    public void IsNotProved(string language)
    {
        Assert.Null(In(language).Proof);
        Assert.Equal("foundry client generate {api} --lang " + language, In(language).Commands.Client);
    }

    [Then(@"^« ([^»]+) » est éprouvé le (.+) sur ([\w.-]+) avec (\d+) exemples vérifiés$")]
    public void IsReady(string language, string day, string contract, int examples)
    {
        chosen = language;
        Assert.Equal(new GeneratorProofViewModel(Instant(day), contract, examples, false), In(language).Proof);
    }

    [Then(@"^« ([^»]+) » est éprouvé, sa preuve ancienne$")]
    public void IsReadyWithAnOldProof(string language)
    {
        Assert.True(In(language).Proof!.Stale);
    }

    [Then(@"^ses paquets sont ceux que liste Kiota, dont « ([^»]+) »$")]
    public void ItsPackagesAre(string package)
    {
        Assert.Equal(new PinnedKiota().PackagesOf(ClientLanguage.Of(chosen)), In(chosen).Packages);
        Assert.Contains(In(chosen).Packages, listed => listed.Name == package);
    }

    [Then(@"^la commande de « ([^»]+) » d'« ([^»]+) » est « ([^»]+) »$")]
    public void TheCommandOfTheOperationIs(string operation, string api, string command) =>
        Assert.Equal(command, In(chosen).Commands.Operations.Replace("{api}", api, StringComparison.Ordinal).Replace("{operation}", operation, StringComparison.Ordinal));

    [Then(@"^la commande du client entier d'« ([^»]+) » est « ([^»]+) »$")]
    public void TheCommandOfTheClientIs(string api, string command) => TheCommandOfTheClientInIs(api, chosen, command);

    [Then(@"^la commande du client entier d'« ([^»]+) » en « ([^»]+) » est « ([^»]+) »$")]
    public void TheCommandOfTheClientInIs(string api, string language, string command) =>
        Assert.Equal(command, In(language).Commands.Client.Replace("{api}", api, StringComparison.Ordinal));

    [Then(@"^Kiota annonce « ([^»]+) » en « (stable|préversion|expérimental) »$")]
    public void KiotaSaysItsMaturity(string language, string maturity) =>
        Assert.Equal(maturity switch { "stable" => ClientMaturity.Stable, "préversion" => ClientMaturity.Preview, _ => ClientMaturity.Experimental }, In(language).Maturity);

    private ClientLanguageViewModel In(string language) => Assert.Single(read!.Languages, read => read.Language == language);

    private static string Record(string language, string version, string day, string contract, int examples) =>
        $$"""{"generator": "Kiota", "language": "{{language}}", "version": "{{version}}", "provedAt": "{{Instant(day):yyyy-MM-dd'T'HH:mm:ss'Z'}}", "contract": "{{contract}}", "examples": {{examples}}}""";

    private static DateTimeOffset Instant(string day) =>
        DateTimeOffset.ParseExact(day, "yyyy-MM-dd 'à' HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
