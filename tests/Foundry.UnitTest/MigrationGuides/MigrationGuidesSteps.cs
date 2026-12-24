using Foundry.UnitTest.Authorization;
// Bindings of migration-guides.feature: the migration guides of the breaking changes of a version proposed, at the
// use-case level (EP-003-S08, FR-304, FR-410, NFR-02). The internal view is the document the last pass of the projection
// kept (KeptCatalogue): acme-payments of payments-team with its delivered examples and the comparison of the pull request
// n°42, its changes as diff.classifier v1 gives them; the requests of the reviewed examples are those kept beside the
// operations (KeptRequests). The reviews are kept by an in-memory journal (KeptReviews). The review of the owner team
// (ReviewMigrationGuidesUseCase), the acceptance and the rejection (AcceptMigrationGuideUseCase,
// RejectMigrationGuideUseCase) and the guides published (ReadMigrationGuidesUseCase) are run as the entry point composes
// them, the reviewing clock fixed; the words « relu par … le … » and « guide de migration non publié » are those of the
// message files. The real routes are walked by Foundry.IntegrationTest (MigrationGuidesApiTest).
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

namespace Foundry.UnitTest.MigrationGuides;

[Binding]
[Scope(Tag = "migration-guides")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class MigrationGuidesSteps
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";
    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly ApiName AcmePayments = new("acme-payments");
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly TeamSpaceId CheckoutTeam = new("checkout-team");
    private static readonly DateTimeOffset Delivered = new(2026, 12, 2, 16, 0, 0, TimeSpan.Zero);

    private readonly List<DeliveredApiExample> examples = [];
    private readonly KeptRequests requests = new();
    private readonly KeptReviews reviews = new();
    private readonly InstanceClock clock = new();
    private readonly Dictionary<string, Dictionary<string, string>> verifiedValues = [];
    private ApiIdentity api = ApiIdentity.Of("acme-payments", "2.4.1");
    private VersionComparison? comparison;
    private MigrationGuidesReviewViewModel? review;
    private MigrationGuideViewModel? proposed;

    [Given(@"^(\S+) v(\S+) de (\S+), en vigueur$")]
    public void AnApiInForce(string name, string version, string team)
    {
        Assert.Equal(PaymentsTeam.Value, team);
        api = ApiIdentity.Of(name, version);
    }

    [Given(@"^l'exemple vérifié « ([^»]+) » de (\S+), relu par (\S+) et rejoué avec succès dans Microcks, a pour requête (\S+) (\S+)$")]
    public void AVerifiedExampleWithoutBody(string example, string operation, string reviewer, string method, string path) =>
        AVerifiedExample(example, operation, reviewer, method, path, null);

    [Given(@"^l'exemple vérifié « ([^»]+) » de (\S+), relu par (\S+) et rejoué avec succès dans Microcks, a pour requête (\S+) (\S+) avec le corps (.+)$")]
    public void AVerifiedExample(string example, string operation, string reviewer, string method, string path, string? body)
    {
        var key = KeyOf(operation);
        examples.Add(new DeliveredApiExample(new ExampleOfOperation(key, example), new ExampleTrace(
            new ExampleMaking(new ExampleAnswer("nominal", "201"), ["dictionary"]),
            new ExampleProof(new ExampleEndorsement(new ExampleReviewer(reviewer, Delivered.AddHours(-2)), Delivered),
                new ExampleReplay(ReplayOutcome.Passed, Delivered.AddHours(1))))));
        requests.Keep(new ImportedExampleRequest(key.Value, example, method, path, string.Empty,
            new Dictionary<string, string> { ["Content-Type"] = "application/json" }, body ?? string.Empty));
        verifiedValues[example] = ValuesOf(path, body ?? string.Empty);
    }

    /// <summary>
    /// An example drawn from the recette traffic that no person reviewed and no test of Microcks replayed: its request is
    /// kept beside the operations first, before the verified ones, so that a guide reading any request would find it.
    /// </summary>
    [Given(@"^l'exemple « ([^»]+) » de (\S+), tiré du trafic de recette et jamais vérifié dans Microcks, a pour requête (\S+) (\S+) avec le corps (.+)$")]
    public void AnExampleOfTheTrafficNeverVerified(string example, string operation, string method, string path, string body)
    {
        var key = KeyOf(operation);
        examples.Insert(0, new DeliveredApiExample(new ExampleOfOperation(key, example), new ExampleTrace(
            new ExampleMaking(new ExampleAnswer("nominal", "201"), ["traffic"]),
            new ExampleEndorsement(null, Delivered))));
        requests.KeepFirst(new ImportedExampleRequest(key.Value, example, method, path, string.Empty,
            new Dictionary<string, string> { ["Content-Type"] = "application/json" }, body));
    }

    [Given(@"^la PR n°(\d+) de « ([^»]+) » propose (\S+) v(\S+), comparée le " + Day + " à " + Time + @", avec ces changements :$")]
    public void APullRequestProposes(int number, string repository, string name, string version, string day, string time, DataTable changes)
    {
        Assert.Equal(AcmePayments.Value, name);
        var operations = changes.Rows.GroupBy(row => (Operation: row["opération"], Key: row["clé"]))
            .Select(operation => new ChangedOperation(
                new OperationName(new OperationKey(operation.Key.Key), new OperationId(operation.Key.Operation)),
                new OperationChanges(operation.Select(ChangeOf))));
        comparison = new VersionComparison(
            new ComparisonSubject(AcmePayments, new ProposingPullRequest(
                new PullRequestKey(new RepositoryName(Forge.GitHub, repository), new PullRequestNumber(number)),
                new PullRequestHead(new Uri($"https://github.com/{repository}/pull/{number}"), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(api.Version, new ApiVersion(version)),
                    new ComparisonPrint(new OperationsPrint("sha256:2.4.1"), new OperationsPrint("sha256:3.0.0"))),
                new ComparisonFindings(ComparisonState.ProposedAt(At(day, time)), ChangedOperations.Of(operations))));
    }

    [Given(@"^le contrat en vigueur donne à (\S+) de (\S+) le type ([^,]+), et l'exemple vérifié « ([^»]+) » la valeur (\S+)$")]
    public void TheContractTypesTheIdentifier(string parameter, string operation, string type, string example, string value)
    {
        var key = KeyOf(operation).Value;
        var declared = type.Split(' ');
        requests.Type(key, parameter, declared[0], declared.ElementAtOrDefault(1));
        requests.Move(example, key.Split(' ')[1].Replace("{" + parameter + "}", value, StringComparison.Ordinal));
    }

    [Given(@"^le contrat en vigueur donne à (\S+) du corps de (\S+) le type (\S+) (\S+), et l'exemple vérifié « ([^»]+) » la valeur (\S+)$")]
    public void TheContractTypesTheMemberOfTheBody(string member, string operation, string type, string format, string example, string value)
    {
        requests.Type(KeyOf(operation).Value, member, type, format, "body");
        requests.Write(example, verifiedValues[example][member], value);
    }

    [Given(@"^payments-team a ouvert sa revue de la nouvelle version d'acme-payments$")]
    [When(@"^payments-team ouvre sa revue de la nouvelle version d'acme-payments$")]
    public async Task PaymentsTeamOpensItsReview() => review = await ReviewOf(PaymentsTeam);

    [Given(@"^le guide proposé pour la suppression de refunds\.cancel est en attente de relecture dans la revue de payments-team$")]
    public async Task TheGuideOfTheRemovalWaitsForItsReview()
    {
        review = await ReviewOf(PaymentsTeam);
        Assert.Equal(MigrationGuideViewModel.Proposed, RemovalOf(review, "refunds.cancel").State);
    }

    [When(@"^Inès corrige l'explication du guide de « ([^»]+) » de (\S+) en « ([^»]+) » puis l'accepte le " + Day + "$")]
    public async Task InesCorrectsThenAccepts(string field, string operation, string explanation, string day)
    {
        var guide = GuideOf(review!, operation, field);
        await AcceptAsync(guide, explanation, day);
    }

    [When(@"^Inès le rejette le " + Day + "$")]
    public Task InesRejectsIt(string day) => RejectAsync(day, SignedInUser.MemberOf(PaymentsTeam.Value));

    [When(@"^Karim, Lecteur de payments-team à qui (\S+) est confiée, le rejette le " + Day + "$")]
    public Task KarimRejectsIt(string api, string day) => RejectAsync(day, SignedInUser.ReaderGiven(new ApiName(api), PaymentsTeam.Value));

    private async Task RejectAsync(string day, SignedInUser reader)
    {
        clock.Now = At(day, "10:00");
        var guide = RemovalOf(review!, "refunds.cancel");
        await new RejectMigrationGuideUseCase(Catalogue(), requests, reviews, clock, reader)
            .HandleAsync(new RejectMigrationGuideCommand(AcmePayments, new MigrationGuideId(guide.Id)), CancellationToken.None);
    }

    [When(@"^Foundry propose le guide du changement de « ([^»]+) » de (\S+)$")]
    public async Task FoundryProposesTheGuide(string field, string operation)
    {
        review = await ReviewOf(PaymentsTeam);
        proposed = GuideOf(review, operation, field);
    }

    [When(@"^Karim, Lecteur de payments-team à qui (\S+) est confiée, accepte ce guide le " + Day + "$")]
    public async Task KarimAcceptsThisGuide(string api, string day) =>
        await AcceptAsync(proposed!, "Envoyez désormais reason.", day, SignedInUser.ReaderGiven(new ApiName(api), PaymentsTeam.Value));

    [When(@"^Inès accepte ce guide le " + Day + "$")]
    public async Task InesAcceptsThisGuide(string day) =>
        await AcceptAsync(proposed!, "Envoyez désormais reason.", day);

    [Then(@"^un guide est proposé pour le changement de « ([^»]+) » de (\S+) avec un appel C# client\.Payments\[""…""\]\.Refunds\.PostAsync avant et après$")]
    public void AGuideIsProposedWithACallBeforeAndAfter(string field, string operation)
    {
        var guide = GuideOf(review!, operation, field);
        Assert.Equal(MigrationGuideViewModel.Proposed, guide.State);
        var calls = Assert.IsType<MigrationCallsViewModel>(guide.Calls);
        Assert.Matches(CallOfRefundsCreate(), calls.Before);
        Assert.Matches(CallOfRefundsCreate(), calls.After!);
    }

    [Then(@"^l'appel après porte reason = ""([^""]+)"" et merchantReference ""([^""]+)"" tirés de l'exemple vérifié « ([^»]+) »$")]
    public void TheCallAfterCarriesTheValuesOfTheVerifiedExample(string reason, string merchantReference, string example)
    {
        var calls = GuideOf(review!, "refunds.create", "reason").Calls!;
        Assert.Equal(example, calls.Example);
        Assert.Contains($"Reason = \"{reason}\"", calls.After, StringComparison.Ordinal);
        Assert.Contains($"MerchantReference = \"{merchantReference}\"", calls.After, StringComparison.Ordinal);
    }

    [Then(@"^l'appel avant ne porte pas reason$")]
    public void TheCallBeforeDoesNotCarryReason()
    {
        var calls = GuideOf(review!, "refunds.create", "reason").Calls!;
        Assert.DoesNotContain("Reason", calls.Before, StringComparison.Ordinal);
        Assert.Contains("MerchantReference = \"CHK-20931\"", calls.Before, StringComparison.Ordinal);
    }

    [Then(@"^les appels avant et après du guide de « ([^»]+) » de (\S+) commencent par (.+)$")]
    public void TheCallsBeforeAndAfterStartWith(string field, string operation, string call)
    {
        var calls = GuideOf(review!, operation, field).Calls!;
        Assert.StartsWith(call, calls.Before, StringComparison.Ordinal);
        Assert.StartsWith(call, calls.After, StringComparison.Ordinal);
    }

    [Then(@"^les appels avant et après du guide de « ([^»]+) » de (\S+) contiennent (.+)$")]
    public void TheCallsBeforeAndAfterHold(string field, string operation, string written)
    {
        var calls = GuideOf(review!, operation, field).Calls!;
        Assert.Contains(written, calls.Before, StringComparison.Ordinal);
        Assert.Contains(written, calls.After, StringComparison.Ordinal);
    }

    [Then(@"^aucune valeur du trafic de recette n'y figure$")]
    public void NoValueOfTheTrafficIsInIt() =>
        Assert.All(LiteralsOf(GuideOf(review!, "refunds.create", "reason")), literal => Assert.Contains(literal, verifiedValues["remboursement partiel"].Values));

    [Then(@"^aucun guide n'est proposé pour le changement de « ([^»]+) » de (\S+)$")]
    public void NoGuideIsProposedFor(string field, string operation)
    {
        Assert.NotEmpty(review!.Guides);
        Assert.DoesNotContain(review.Guides, guide => guide.Operation == operation);
        Assert.DoesNotContain(review.Guides, guide => FieldOf(guide) == field);
    }

    [Then(@"^le guide publié de « ([^»]+) » de (\S+) porte l'explication « ([^»]+) »$")]
    public async Task ThePublishedGuideCarriesTheExplanation(string field, string operation, string explanation)
    {
        var published = GuideOf(await PublishedAsync(), operation, field);
        Assert.Equal(MigrationGuideViewModel.Accepted, published.State);
        Assert.Equal(explanation, published.Explanation);
    }

    [Then(@"^il porte « ([^»]+) »$")]
    public async Task ItCarries(string reviewed)
    {
        var published = Assert.Single((await PublishedAsync()).Guides);
        Assert.Equal(reviewed, French.Text("ui.migrationGuides.reviewed", published.ReviewedBy!, published.ReviewedAt!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
    }

    [Then(@"^une seconde relecture de ce guide est refusée : sa relecture est définitive$")]
    public async Task ASecondReviewIsRefused()
    {
        var guide = GuideOf(await PublishedAsync(), "refunds.create", "reason");
        await Assert.ThrowsAsync<MigrationGuideAlreadyReviewedException>(() =>
            new RejectMigrationGuideUseCase(Catalogue(), requests, reviews, clock, SignedInUser.MemberOf(PaymentsTeam.Value))
                .HandleAsync(new RejectMigrationGuideCommand(AcmePayments, new MigrationGuideId(guide.Id)), CancellationToken.None));
        Assert.Equal(MigrationGuideViewModel.Accepted, GuideOf(await PublishedAsync(), "refunds.create", "reason").State);
    }

    [Then(@"^Karim, (?:de )?((?:Lecteur de )?\S+), ne peut relire aucun guide d'acme-payments$")]
    public async Task KarimCanReviewNoGuide(string team)
    {
        foreach (var guide in (await ReviewOf(PaymentsTeam)).Guides)
        {
            var id = new MigrationGuideId(guide.Id);
            await Assert.ThrowsAsync<MigrationGuideNotFoundException>(() => new AcceptMigrationGuideUseCase(Catalogue(), requests, reviews, clock, SignedInUser.Described(team))
                .HandleAsync(new AcceptMigrationGuideCommand(AcmePayments, id, new GuideExplanation("Karim l'accepte.")), CancellationToken.None));
            await Assert.ThrowsAsync<MigrationGuideNotFoundException>(() => new RejectMigrationGuideUseCase(Catalogue(), requests, reviews, clock, SignedInUser.Described(team))
                .HandleAsync(new RejectMigrationGuideCommand(AcmePayments, id), CancellationToken.None));
        }
    }

    [Then(@"^aucun guide n'est publié pour la suppression de (\S+)$")]
    public async Task NoGuideIsPublishedForTheRemovalOf(string operation) =>
        Assert.DoesNotContain((await PublishedAsync()).Guides, guide => guide.Operation == operation);

    [Then(@"^le changement reste « ([^»]+) » dans la revue de payments-team$")]
    public async Task TheChangeStaysUnpublished(string unpublished)
    {
        var guide = RemovalOf(await ReviewOf(PaymentsTeam), "refunds.cancel");
        Assert.Equal(MigrationGuideViewModel.Rejected, guide.State);
        Assert.Null(guide.Explanation);
        Assert.Equal(unpublished, French.Text("ui.migrationGuides.unpublished"));
    }

    [Then(@"^Karim, de checkout-team, ne voit aucun guide sur la suppression de (\S+)$")]
    public async Task KarimSeesNoGuideOn(string operation)
    {
        var karim = await ReviewOf(CheckoutTeam);
        Assert.Null(karim.Team);
        Assert.Empty(karim.Guides);
        Assert.DoesNotContain((await PublishedAsync()).Guides, guide => guide.Operation == operation);
    }

    [Then(@"^l'IBAN « ([^»]+) » n'apparaît ni dans le guide proposé ni dans le guide publié$")]
    public async Task TheIbanAppearsInNoGuide(string iban)
    {
        var published = GuideOf(await PublishedAsync(), "refunds.create", "reason");
        Assert.NotNull(proposed!.Calls);
        Assert.NotNull(published.Calls);
        Assert.All(new[] { proposed, published }, guide => Assert.DoesNotContain(iban, Written(guide), StringComparison.Ordinal));
    }

    [Then(@"^seules les valeurs de l'exemple vérifié « ([^»]+) » y figurent$")]
    public async Task OnlyTheValuesOfTheVerifiedExampleAreInIt(string example)
    {
        var published = GuideOf(await PublishedAsync(), "refunds.create", "reason");
        Assert.Equal(example, proposed!.Calls!.Example);
        Assert.Equal(example, published.Calls!.Example);
        Assert.All(LiteralsOf(proposed).Concat(LiteralsOf(published)), literal => Assert.Contains(literal, verifiedValues[example].Values));
    }

    private async Task AcceptAsync(MigrationGuideViewModel guide, string explanation, string day, SignedInUser? reader = null)
    {
        clock.Now = At(day, "10:00");
        await new AcceptMigrationGuideUseCase(Catalogue(), requests, reviews, clock, reader ?? SignedInUser.MemberOf(PaymentsTeam.Value)).HandleAsync(
            new AcceptMigrationGuideCommand(AcmePayments, new MigrationGuideId(guide.Id), new GuideExplanation(explanation)), CancellationToken.None);
    }

    private Task<MigrationGuidesReviewViewModel> ReviewOf(TeamSpaceId team) =>
        new ReviewMigrationGuidesUseCase(Catalogue(), requests, reviews, SignedInUser.MemberOf(team.Value)).HandleAsync(new ReviewMigrationGuidesQuery(AcmePayments), CancellationToken.None);

    private async Task<MigrationGuidesReviewViewModel> PublishedAsync() =>
        new(null, (await new ReadMigrationGuidesUseCase(Catalogue(), reviews, SignedInUser.MemberOf()).HandleAsync(new ReadMigrationGuidesQuery(AcmePayments), CancellationToken.None)).Guides);

    /// <summary>The document of the last pass: acme-payments of payments-team, its delivered examples and the comparison of the pull request.</summary>
    private KeptCatalogue Catalogue() => new(InternalCatalogue.Of(
        CatalogueEntries.Of([new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([PaymentsTeam]), new ImportDate(Delivered.AddDays(-1))))
            .ExaminedAs(ApiExamples.Of(examples))], []),
        new CataloguePass(new DateTimeOffset(2026, 12, 9, 9, 50, 0, TimeSpan.Zero), VersionComparisons.Of(comparison is null ? [] : [comparison]))));

    private static MigrationGuideViewModel GuideOf(MigrationGuidesReviewViewModel guides, string operation, string field) =>
        Assert.Single(guides.Guides, guide => guide.Operation == operation && FieldOf(guide) == field);

    private static MigrationGuideViewModel RemovalOf(MigrationGuidesReviewViewModel guides, string operation) =>
        Assert.Single(guides.Guides, guide => guide.Operation == operation && guide.Change.Kind == "operation" && guide.Change.Sign == "removed");

    /// <summary>The field a change is about: the last segment of its location; none for an operation.</summary>
    private static string? FieldOf(MigrationGuideViewModel guide) => guide.Change.Location.Count == 0 ? null : guide.Change.Location[^1];

    private static OperationChange ChangeOf(DataTableRow row) => new(
        new ChangeSite(new ChangePlace(new MessagePart(row["partie"]), [.. row["emplacement"].Split('.', StringSplitOptions.RemoveEmptyEntries)]),
            new ChangeFacet(new ChangeKind(row["genre"]), new ChangeValue(string.Empty))),
        new ChangeJudgement(new ChangeSign(row["signe"]), new ChangeVerdict(row["classement"])));

    private static OperationKey KeyOf(string operation) => new(operation switch
    {
        "refunds.create" => "POST /payments/{paymentId}/refunds",
        "refunds.cancel" => "DELETE /payments/{paymentId}/refunds/{refundId}",
        _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, "no operation of acme-payments of that name"),
    });

    /// <summary>The values of an example: the segments of its path and the members of its body, by name.</summary>
    private static Dictionary<string, string> ValuesOf(string path, string body)
    {
        var values = path.Split('/', StringSplitOptions.RemoveEmptyEntries).ToDictionary(segment => "path:" + segment, segment => segment);
        foreach (Match member in BodyMember().Matches(body))
        {
            values[member.Groups["name"].Value] = member.Groups["text"].Success ? member.Groups["text"].Value : member.Groups["number"].Value;
        }

        return values;
    }

    /// <summary>Every value written in the calls of a guide: its strings and its numbers.</summary>
    private static IEnumerable<string> LiteralsOf(MigrationGuideViewModel guide) =>
        Literal().Matches(Written(guide)).Select(literal => literal.Groups["text"].Success ? literal.Groups["text"].Value : literal.Groups["number"].Value);

    private static string Written(MigrationGuideViewModel guide) =>
        string.Join('\n', guide.Explanation, guide.Calls?.Before, guide.Calls?.After);

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + "T" + time + "Z", "yyyy-MM-dd'T'HH:mm'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    [GeneratedRegex(@"client\.Payments\[""[^""]+""\]\.Refunds\.PostAsync\(")]
    private static partial Regex CallOfRefundsCreate();

    [GeneratedRegex(@"""(?<name>[^""]+)""\s*:\s*(?:""(?<text>[^""]*)""|(?<number>-?\d+(?:\.\d+)?))")]
    private static partial Regex BodyMember();

    [GeneratedRegex(@"""(?<text>[^""]*)""|(?<![\w.])(?<number>-?\d+(?:\.\d+)?)(?![\w.])")]
    private static partial Regex Literal();
}
