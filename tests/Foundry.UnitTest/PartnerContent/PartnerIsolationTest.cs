using System.Text;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.PartnerContent;

/// <summary>
/// The isolation of a partner company from the internal view (FR-607, NFR-02, Q4). The internal view of a test company is
/// filled with landmark values (counts of traffic, divergences, an audit, the owner team, the repository, the reviewer, the
/// kinds of origin of the values, a value of a team dictionary in the body of an example, and what the owner team masked, named
/// in the texts of the contract too, as are a team, a service, a repository and an API not open); a pass writes the document of
/// the company, in a file and in SQLite. The document is compared with a white list of members: any member outside it
/// fails, whatever its value. Then its page, its Markdown and its index are read as a partner reads them: none holds a
/// landmark. The document read back also answers the same page as the one written.
/// </summary>
public sealed class PartnerIsolationTest : IDisposable
{
    private static readonly PartnerCompany Lumen = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly DateTimeOffset Pass = new(2027, 1, 6, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Reviewed = new(2027, 1, 5, 9, 0, 0, TimeSpan.Zero);

    /// <summary>Every member a document of a partner company may hold, by its path; an array is read through <c>[]</c>.</summary>
    private static readonly HashSet<string> WhiteList =
    [
        "company", "apis", "apis[]", "apis[].operations", "apis[].operations[].fields", "apis[].operations[].examples", "apis[].name", "apis[].version", "apis[].verifiedAt", "apis[].description", "apis[].operations[]",
        "apis[].operations[].key", "apis[].operations[].id", "apis[].operations[].group", "apis[].operations[].description",
        "apis[].operations[].fields[]", "apis[].operations[].fields[].name", "apis[].operations[].fields[].place",
        "apis[].operations[].fields[].required", "apis[].operations[].fields[].type", "apis[].operations[].fields[].type.kind",
        "apis[].operations[].fields[].type.items", "apis[].operations[].fields[].type.format", "apis[].operations[].fields[].type.unit",
        "apis[].operations[].fields[].rules", "apis[].operations[].fields[].rules.values", "apis[].operations[].fields[].rules.values[]",
        "apis[].operations[].fields[].rules.minimum", "apis[].operations[].fields[].rules.minimum.value",
        "apis[].operations[].fields[].rules.minimum.exclusive", "apis[].operations[].fields[].rules.maximum",
        "apis[].operations[].fields[].rules.maximum.value", "apis[].operations[].fields[].rules.maximum.exclusive",
        "apis[].operations[].fields[].rules.minLength", "apis[].operations[].fields[].rules.maxLength",
        "apis[].operations[].fields[].rules.pattern", "apis[].operations[].fields[].rules.minItems",
        "apis[].operations[].fields[].rules.maxItems", "apis[].operations[].answers", "apis[].operations[].answers[]", "apis[].operations[].answers[].status",
        "apis[].operations[].answers[].body", "apis[].operations[].answers[].body.readable", "apis[].operations[].answers[].body.type", "apis[].operations[].answers[].body.fields", "apis[].operations[].answers[].body.fields[]",
        "apis[].operations[].answers[].body.fields[].name", "apis[].operations[].answers[].body.fields[].place", "apis[].operations[].answers[].body.fields[].required",
        "apis[].operations[].answers[].body.fields[].type", "apis[].operations[].answers[].body.fields[].type.kind", "apis[].operations[].answers[].body.fields[].type.items",
        "apis[].operations[].answers[].body.fields[].type.format", "apis[].operations[].answers[].body.fields[].type.unit", "apis[].operations[].answers[].body.fields[].rules",
        "apis[].operations[].answers[].body.fields[].rules.values", "apis[].operations[].answers[].body.fields[].rules.minimum", "apis[].operations[].answers[].body.fields[].rules.maximum",
        "apis[].operations[].answers[].body.fields[].rules.minLength", "apis[].operations[].answers[].body.fields[].rules.maxLength", "apis[].operations[].answers[].body.fields[].rules.pattern",
        "apis[].operations[].answers[].body.fields[].rules.minItems", "apis[].operations[].answers[].body.fields[].rules.maxItems", "apis[].operations[].examples[]", "apis[].operations[].examples[].name",
        "apis[].operations[].examples[].technique", "apis[].operations[].examples[].status", "apis[].operations[].examples[].reviewedAt",
        "apis[].changes", "apis[].changes[]", "apis[].changes[].current", "apis[].changes[].proposed", "apis[].changes[].onlyProposed", "apis[].changes[].servedUntil",
        "apis[].changes[].changes", "apis[].changes[].changes[]", "apis[].changes[].changes[].key", "apis[].changes[].changes[].id",
        "apis[].changes[].changes[].part", "apis[].changes[].changes[].location", "apis[].changes[].changes[].location[]",
        "apis[].changes[].changes[].kind", "apis[].changes[].changes[].value", "apis[].changes[].changes[].sign",
        "apis[].changes[].changes[].verdict", "apis[].changes[].changes[].reviewedOn", "apis[].changes[].changes[].explanation",
        "apis[].changes[].changes[].before", "apis[].changes[].changes[].after",
    ];

    /// <summary>What the internal view knows and a partner never reads.</summary>
    private static readonly string[] Landmarks =
    [
        "1240", "1 240", "1\u202F240", "3170", "payments-team", "payments-contracts", "Inès", "dictionary", "motif métier interne",
        "refundReason", "sha256", "checkout-service", "2025",
        // What the owner team masked (FR-602), a field of a response among it, whose change no partner reads either (FR-609).
        // An API not open, which the texts of the contract name.
        "acme-ledger",
        "refunds.purge", "/refunds/{id}", "noteInterne", "exemple-masque", "scoreDeRisque", "remboursement-noteInterne",
    ];

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-partner-isolation-").FullName;
    private readonly List<string> skipped = [];
    private readonly Lazy<SqliteStateDatabase> database;

    public PartnerIsolationTest()
    {
        database = new(() => new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)));
    }

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_document_of_a_partner_holds_only_white_listed_members_and_no_landmark(string mode)
    {
        var store = StoreOf(mode);
        await ProjectAsync(store);

        var document = await DocumentAsync(mode);
        var members = Members(JsonDocument.Parse(document).RootElement, string.Empty).ToHashSet();
        Assert.Empty(members.Except(WhiteList));
        Assert.Contains("apis[].operations[].examples[].reviewedAt", members);
        Assert.Contains("apis[].changes[].changes[].after", members);
        Assert.Contains("apis[].changes[].servedUntil", members);
        var written = Written(document);
        Assert.Contains("Remboursements d'un paiement.", written, StringComparison.Ordinal);
        Assert.All(Landmarks, landmark => Assert.DoesNotContain(landmark, written, StringComparison.Ordinal));
        Assert.Empty(skipped);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_page_the_Markdown_and_the_index_of_a_partner_hold_no_landmark(string mode)
    {
        var store = StoreOf(mode);
        await ProjectAsync(store);
        var lea = PartnerUser.Of("lumen-bank");

        var page = await new ReadPartnerOperationUseCase(store, lea).HandleAsync(new ReadPartnerOperationQuery("acme-payments", "refunds.create"), Token);
        var api = await new ReadPartnerApiUseCase(store, lea).HandleAsync(new ReadPartnerApiQuery("acme-payments"), Token);
        var wording = new MessagesOperationContextWording();
        foreach (var language in new[] { Language.French, Language.English })
        {
            var markdown = new WritePartnerOperationContextUseCase(wording).Handle(new WritePartnerOperationContextQuery(page, language));
            var index = await new WritePartnerIndexUseCase(store, new PartnersOf(Lumen), lea, wording).HandleAsync(new WritePartnerIndexQuery(language), Token);
            Assert.All(Landmarks, landmark => Assert.DoesNotContain(landmark, markdown + index, StringComparison.Ordinal));
        }

        var changes = await new ReadPartnerChangesUseCase(store, lea).HandleAsync(new ReadPartnerChangesQuery("acme-payments"), Token);
        var home = await new ReadPartnerCatalogueUseCase(store, new PartnersOf(Lumen), lea).HandleAsync(new ReadPartnerCatalogueQuery(), Token);
        Assert.Equal("Amount = 25, Reason = RefundReason.Other", Assert.Single(Assert.Single(changes.Versions).Changes).Guide.After);
        Assert.Equal([new PartnerNoticeViewModel("acme-payments", "refunds.create", new DateOnly(2027, 1, 5))], home.Notices);
        var shown = Written(JsonSerializer.Serialize(page)) + Written(JsonSerializer.Serialize(api)) + Written(JsonSerializer.Serialize(changes)) + Written(JsonSerializer.Serialize(home));
        Assert.All(Landmarks, landmark => Assert.DoesNotContain(landmark, shown, StringComparison.Ordinal));
        Assert.Equal(["remboursement-partiel-25-eur", "devise-inconnue"], page.Examples.Select(example => example.Example));
        Assert.Equal(new PartnerExampleViewModel("devise-inconnue", "error", "422", "declared-error", Reviewed), page.Examples[1]);
        Assert.Equal(("acme-payments", "2.3.0", Pass, "Remboursements d'un paiement."), (api.Name, api.Version, api.VerifiedAt, api.Description));
        Assert.Equal([new OperationSummaryViewModel("refunds.create", "POST /refunds", "remboursements"), new OperationSummaryViewModel("refunds.list", "GET /refunds", null), new OperationSummaryViewModel("balances.list", "GET /balances", null)], api.Operations);
        Assert.Equal(("POST /refunds", "remboursements", "Rembourse un paiement."), (page.Key, page.Group, page.Description));
    }

    /// <summary>A pass of the views of the partner companies over an internal view full of landmarks.</summary>
    private async Task ProjectAsync(IPartnerCatalogueStoreGateway store)
    {
        var catalogue = new FileCatalogueStore(folder);
        var operations = new FileApiOperationsStore(folder);
        var journal = new FilePartnerDecisionJournal(folder);
        var proposal = PaymentsProposal.Of(new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)), "3.0.0", Pass, [new ChangedOperation(
            new OperationName(new OperationKey("POST /refunds"), new OperationId("refunds.create")),
            new OperationChanges([PaymentsProposal.Change("request", "body.reason", "required", string.Empty, "added", "breaking"), PaymentsProposal.Change("201", "body.scoreDeRisque", "type", "string", "added", "breaking")]))]);
        var guides = new FileMigrationGuideJournal(folder);
        foreach (var change in proposal.Outcome.Findings.Operations.Single().Changes)
        {
            await guides.RecordAsync(Payments.Name, new MigrationGuideReview(
                MigrationGuideId.Of(proposal, new NamedChange(proposal.Outcome.Findings.Operations.Single().Name, change)),
                new GuideVerdict(new GuideReviewer(new TeamSpaceId("payments-team"), Reviewed), new PublishedGuide(new GuideExplanation("Envoyez reason."),
                    new MigrationCalls(new GuideExample("remboursement-partiel-25-eur", false), new CallPair("Amount = 25", "Amount = 25, Reason = RefundReason.Other"))))), Token);
        }

        var ends = new FileServiceEndJournal(folder);
        await ends.RecordAsync(Payments.Name, new AnnouncementId(Guid.NewGuid()),
            new ServiceEndAnnouncement(new ServiceEndChange(new ServiceEnd(Payments.Version, new DateOnly(2027, 3, 31)), null), new AnnouncementTrace(new TeamSpaceId("payments-team"), Reviewed)), Token);
        await catalogue.WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of([Entry(), Ledger], []), new CataloguePass(Pass, VersionComparisons.Of([proposal]))), Token);
        await operations.WriteAsync(Payments, Described(),
            new OperationsTraffic(Pass, [new OperationTraffic("POST /refunds", 3170, [new FieldTraffic("amount", 1240)]) { Consumers = [new ConsumerTraffic("checkout-service", 3170)] }]),
            [new ImportedExampleRequest("POST /refunds", "remboursement-partiel-25-eur", "POST", "/refunds", string.Empty, new Dictionary<string, string>(),
                """{"amount":2500,"reason":"motif métier interne"}""")], Token);
        await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(
            new PartnerMove(new PartnerOpening(Payments.Name, Lumen.Id), PartnerDecisionKind.Opening), new PartnerDecisionTrace(new PartnerDecider("Inès"), Pass.AddHours(-1))), Token);
        var refund = new OperationKey("POST /refunds");
        foreach (var part in (MaskedPart[])[new MaskedOperation(new OperationKey("DELETE /refunds/{id}")), new MaskedField(refund, new FieldSpot("body", "noteInterne")), new MaskedField(refund, new FieldSpot("response 201", "scoreDeRisque")), new MaskedExample(refund, "exemple-masque")])
        {
            await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerMaskDecision(
                new PartnerMaskMove(new ApiMask(Payments.Name, new PartnerMask(part, null)), PartnerMaskKind.Masking), new PartnerDecisionTrace(new PartnerDecider("Inès"), Pass)), Token);
        }

        await new ProjectPartnerCataloguesUseCase(new VisibleKeptCatalogue(catalogue, new FileVisibilityJournal(folder)), PartnerContentOf.Of(operations, guides, ends), journal, new PartnersOf(Lumen), store)
            .HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token);
    }

    /// <summary>An API open to nobody.</summary>
    private static CatalogueEntry Ledger => new(new ServedApi(ApiIdentity.Of("acme-ledger", "1.4.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("ledger-team")]), new ImportDate(null)));

    private static CatalogueEntry Entry() =>
        new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest),
                new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportOrigin(new ImportDate(new DateTimeOffset(2025, 3, 1, 0, 0, 0, TimeSpan.Zero)), new RepositoryName(Forge.GitHub, "acme/payments-contracts"))))
            .AuditedAs(CatalogueAudit.Succeeded(new AuditedPrint("sha256:payments"), new FindingCounts(2, 1), Pass))
            .ObservedAs(TrafficDivergences.Of(new DivergenceCounts(0, 0, 0), Pass))
            .ExaminedAs(ApiExamples.Of(
            [
                Example("remboursement-partiel-25-eur", new ExampleAnswer("boundary-values", "201"), new ExampleReviewer("Inès", Reviewed), ReplayOutcome.Passed),
                Example("devise-inconnue", new ExampleAnswer("declared-error", "422"), new ExampleReviewer("Inès", Reviewed), ReplayOutcome.Passed),
                Example("exemple-masque", new ExampleAnswer("nominal", "201"), new ExampleReviewer("Inès", Reviewed), ReplayOutcome.Passed),
                Example("remboursement-noteInterne", new ExampleAnswer("nominal", "201"), new ExampleReviewer("Inès", Reviewed), ReplayOutcome.Passed),
                Example("remboursement-checkout-service", new ExampleAnswer("nominal", "201"), new ExampleReviewer("Inès", Reviewed), ReplayOutcome.Passed),
                Example("remboursement-automatique", new ExampleAnswer("nominal", "201"), null, ReplayOutcome.Passed),
                Example("remboursement-rejoue-en-echec", new ExampleAnswer("nominal", "201"), new ExampleReviewer("Inès", Reviewed), ReplayOutcome.Failed),
            ]));

    private static DeliveredApiExample Example(string name, ExampleAnswer answer, ExampleReviewer? reviewer, ReplayOutcome outcome) =>
        new(new ExampleOfOperation(new OperationKey("POST /refunds"), name),
            new ExampleTrace(new ExampleMaking(answer, new ValueList<string>(["dictionary", "traffic"])),
                new ExampleProof(new ExampleEndorsement(reviewer, Pass.AddDays(-1)), new ExampleReplay(outcome, Pass.AddHours(-2)))));

    private static readonly CatalogueFieldRules NoRule = new([], null, null, null, null, null, null, null);

    private static CatalogueOperationDescription Described() => new(
    [
        new CatalogueOperation("POST /refunds", "refunds.create", "remboursements",
        [
            new CatalogueField("amount", "body", new CatalogueFieldType("integer", null, "int64", "centimes"), true,
                new CatalogueFieldRules([], new CatalogueBound("1", false), new CatalogueBound("99999999", false), null, null, null, null, null)),
            new CatalogueField("currency", "body", new CatalogueFieldType("string", null, null, null), true,
                new CatalogueFieldRules(["EUR", "USD"], null, null, 3, 3, "^[A-Z]{3}$", null, null)),
            new CatalogueField("lines[].sku", "body", new CatalogueFieldType("array", "string", null, null), false,
                new CatalogueFieldRules([], null, new CatalogueBound("10", true), null, null, null, 1, 5)),
            // Each text of a field names the inside: a team, a service, a repository or an API not open.
            new CatalogueField("channel", "body", new CatalogueFieldType("string", null, "payments-team", "checkout-service"), false,
                new CatalogueFieldRules(["WEB", "CHECKOUT_SERVICE", "checkout-service"], null, null, null, null, "^checkout-service$", null, null))
            {
                Meaning = new CatalogueFieldMeaning { Description = "Voir acme-ledger.", Default = "checkout-service", Example = "payments-contracts" },
            },
            new CatalogueField("noteInterne", "body", new CatalogueFieldType("object", null, null, null), false, NoRule),
            new CatalogueField("noteInterne.auteur", "body", new CatalogueFieldType("string", null, null, null), true, NoRule),
        ])
        {
            Description = "Rembourse un paiement.",
        },
        new CatalogueOperation("DELETE /refunds/{id}", "refunds.purge", "remboursements", []),
        new CatalogueOperation("GET /refunds", "refunds.list", "remboursements avec noteInterne", []) { Description = "Liste ce que refunds.purge n'a pas supprimé." },
        new CatalogueOperation("GET /balances", "balances.list", "payments-team", []) { Description = "Lue par checkout-service.", Security = ["apiKey header X-Checkout-Service"] },
    ])
    {
        Description = "Remboursements d'un paiement.",
        License = new CatalogueLicense("Licence de payments-team", null),
        Answers =
        [
            new CatalogueAnswer("POST /refunds", "201", ["scoreDeRisque"]),
            new CatalogueAnswer("GET /balances", "200", ["total"])
            {
                Body = new CatalogueAnswerBody(true, null, [new CatalogueField("total", "response 200", new CatalogueFieldType("integer", null, null, null), true, NoRule) { Meaning = new CatalogueFieldMeaning { Description = "Calculé par acme-ledger." } }])
                {
                    Description = "Voir payments-contracts.",
                },
            },
        ],
    };

    /// <summary>The paths of every member of this element, an array read through <c>[]</c>.</summary>
    private static IEnumerable<string> Members(JsonElement element, string path) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(member =>
            Members(member.Value, path.Length == 0 ? member.Name : path + "." + member.Name).Prepend(path.Length == 0 ? member.Name : path + "." + member.Name)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(item => Members(item, path + "[]").Prepend(path + "[]")),
        _ => [],
    };

    /// <summary>Every name and value of this JSON, one per line, as a reader sees them: « Inès », never <c>In\u00E8s</c>.</summary>
    private static string Written(string json)
    {
        using var read = JsonDocument.Parse(json);
        return string.Join('\n', Texts(read.RootElement));
    }

    private static IEnumerable<string> Texts(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(member => Texts(member.Value).Prepend(member.Name)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Texts),
        _ => [element.ToString()],
    };

    private async Task<string> DocumentAsync(string mode)
    {
        if (mode == "file")
        {
            return await File.ReadAllTextAsync(Path.Combine(folder, ".catalogue", "partners", "lumen-bank.json"), Encoding.UTF8, Token);
        }

        await using var connection = await ((IStateDatabase)database.Value).OpenConnectionAsync(Token);
        return (await StateCommands.TextsAsync(connection, null, "SELECT document FROM partner_catalogues WHERE company = @company", Token, ("@company", (object)"lumen-bank")))[0];
    }

    private IPartnerCatalogueStoreGateway StoreOf(string mode) => mode == "file"
        ? new FilePartnerCatalogueStore(folder, skipped.Add)
        : new DatabasePartnerCatalogueStore(database.Value, skipped.Add);

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
