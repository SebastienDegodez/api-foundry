using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

// Bindings of partner-changes.feature: what a partner reads of the breaking changes of an API open to their company, at the
// use-case level (EP-006-S13, FR-609, FR-607, FR-602, NFR-07). The internal view a pass kept, with the comparison of the pull
// request, the operations kept beside it with their traffic, the journals of the guides, of the ends of service, of the
// openings and masks, of the team spaces and of the visibility, and the views of the companies are the real file adapters, in a temporary
// directory. The guides are accepted by the use case the owner team calls (AcceptMigrationGuideUseCase), or, when the scenario
// writes their text, recorded in the journal. The views are written again after each event, as the pass does; what a partner
// reads is read back from them, and written with the product's French labels (MessageBundle).
namespace Foundry.UnitTest.PartnerChanges;

[Binding]
[Scope(Tag = "partner-changes")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PartnerChangesSteps : IDisposable
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string Team = "payments-team";
    private const string Reviewed = "remboursement-partiel-25-eur";
    private const string FromTraffic = "capture-recette";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly PartnerCompany NordaBank = new(new PartnerCompanyId("norda-bank"), "Norda Bank");
    private static readonly ApiName Payments = new("acme-payments");
    private static readonly OperationKey Refunds = new("POST /refunds");
    private static readonly IUserAuthorization Lea = PartnerUser.Of(LumenBank.Id.Value);
    private static readonly IUserAuthorization Ana = PartnerUser.Of(NordaBank.Id.Value);
    private static readonly CatalogueFieldRules NoRule = new([], null, null, null, null, null, null, null);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-partner-changes-").FullName;
    private readonly PassTime clock = new() { Now = At("2026-12-09") };
    private readonly CompaniesKnown companies = new();
    private readonly TeamsKnown teams = new("cart-service", "cart-team", "ledger-team");
    private readonly FileCatalogueStore catalogue;
    private readonly FileVisibilityJournal visibilities;
    private readonly VisibleKeptCatalogue kept;
    private readonly FileApiOperationsStore operations;
    private readonly FilePartnerDecisionJournal journal;
    private readonly FileMigrationGuideJournal guides;
    private readonly FileServiceEndJournal ends;
    private readonly FilePartnerCatalogueStore views;
    private readonly FileSpaceJournal spaces;
    private VersionComparisons comparisons = VersionComparisons.None;
    private string inForce = "2.3.0";
    private readonly List<CatalogueEntry> entries = [];

    public PartnerChangesSteps()
    {
        catalogue = new FileCatalogueStore(directory);
        visibilities = new FileVisibilityJournal(directory);
        kept = new VisibleKeptCatalogue(catalogue, visibilities);
        operations = new FileApiOperationsStore(directory);
        journal = new FilePartnerDecisionJournal(directory);
        guides = new FileMigrationGuideJournal(directory);
        ends = new FileServiceEndJournal(directory);
        views = new FilePartnerCatalogueStore(directory);
        spaces = new FileSpaceJournal(directory);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^Lumen Bank et Norda Bank sont des entreprises partenaires de la plateforme$")]
    public async Task TheCompaniesAreDeclared() =>
        Assert.Equal(["Lumen Bank", "Norda Bank"], (await companies.ReadAsync(Token)).Select(declared => declared.Declared.Company.Name));

    [Given(@"^acme-payments v(\S+) de payments-team, dont refunds\.create est appelé par (\S+)$")]
    public async Task AcmePaymentsIsServed(string version, string consumer)
    {
        await operations.WriteAsync(ApiIdentity.Of(Payments.Value, version), new CatalogueOperationDescription(
            [
                new CatalogueOperation(Refunds.Value, "refunds.create", "Remboursements", [Field("amount", "body"), Field("reason", "body")]),
                new CatalogueOperation("DELETE /methods/{id}", "methods.delete", "Moyens", [Field("id", "path")]),
            ])
        {
            Answers = [new CatalogueAnswer(Refunds.Value, "201", ["id", "internalRiskScore"])],
        },
            new OperationsTraffic(clock.Now, [new OperationTraffic(Refunds.Value, 1240, [new FieldTraffic("amount", 1240)]) { Consumers = [new ConsumerTraffic(consumer, 1240)] }]),
            [Request(Refunds.Value, Reviewed, """{"amount":1250,"reason":"customer_request"}"""), Request("DELETE /methods/{id}", "retrait", string.Empty)], Token);
        await WriteCatalogueAsync();
    }

    [Given(@"^Inès, de payments-team, a ouvert acme-payments à (Lumen Bank|Norda Bank) le " + Day + "$")]
    [Given(@"^Inès, de payments-team, ouvre acme-payments à (Norda Bank) le " + Day + "$")]
    [When(@"^Inès, de payments-team, ouvre acme-payments à (Lumen Bank|Norda Bank) le " + Day + "$")]
    public async Task InesOpens(string company, string day)
    {
        clock.Now = At(day);
        await DecideAsync(company, PartnerDecisionKind.Opening);
    }

    [When(@"^Inès ferme acme-payments à (Lumen Bank)$")]
    public async Task InesCloses(string company) => await DecideAsync(company, PartnerDecisionKind.Closing);

    [When(@"^acme-payments devient privée$")]
    public async Task ThePaymentsBecomePrivate() => await MakePrivateAsync(Payments.Value, Team);

    [Given(@"^Inès(?:, de payments-team,)? (masque aux partenaires|lève le masque du) (?:le )?champ « (\S+) » de la réponse (\d+) de refunds\.create$")]
    [When(@"^Inès(?:, de payments-team,)? (masque aux partenaires|lève le masque du) (?:le )?champ « (\S+) » de la réponse (\d+) de refunds\.create$")]
    public async Task InesMasksAField(string move, string field, string status) =>
        await MaskAsync(new MaskedField(Refunds, new FieldSpot("response " + status, field)), move == "masque aux partenaires" ? PartnerMaskKind.Masking : PartnerMaskKind.Lifting);

    [When(@"^Inès, de payments-team, masque aux partenaires l'opération methods\.delete$")]
    public async Task InesMasksAnOperation() => await MaskAsync(new MaskedOperation(new OperationKey("DELETE /methods/{id}")), PartnerMaskKind.Masking);

    [Given(@"^la PR n°42 de « ([^»]+) » propose acme-payments v(\S+) avec ces changements :$")]
    public async Task APullRequestProposes(string repository, string version, DataTable changes)
    {
        Compare(PaymentsProposal.Of(new PullRequestKey(new RepositoryName(Forge.GitHub, repository), new PullRequestNumber(42)), version, At("2026-12-11"),
            changes.Rows.GroupBy(row => (Name: row["opération"], Key: row["clé"])).Select(operation => new ChangedOperation(
                new OperationName(new OperationKey(operation.Key.Key), new OperationId(operation.Key.Name)),
                new OperationChanges(operation.Select(row => PaymentsProposal.Change(row["partie"], row["emplacement"], row["genre"], row["valeur"], row["signe"], row["classement"])))))));
        await WriteCatalogueAsync();
    }

    [Given(@"^acme-billing, de billing-team, n'est ouverte à personne, et acme-cards, de cards-team, est privée, son contrat dans « (\S+) »$")]
    public async Task OtherApisAreNotOpen(string repository)
    {
        entries.Add(Entry("acme-billing", "billing-team"));
        entries.Add(Entry("acme-cards", "cards-team", new RepositoryName(Forge.GitHub, repository)));
        await WriteCatalogueAsync();
        await MakePrivateAsync("acme-cards", "cards-team");
    }

    [Given(@"^la PR n°57 propose aussi acme-payments v(\S+), où refunds\.create retire « ([^»]+) », son guide publié le " + Day + "$")]
    public async Task AnotherPullRequestProposes(string version, string place, string day)
    {
        Compare(PaymentsProposal.Of(new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(57)), version, At("2026-12-12"),
            [new ChangedOperation(new OperationName(Refunds, new OperationId("refunds.create")), new OperationChanges([PaymentsProposal.Change("request", place, "property", string.Empty, "removed", "breaking")]))]));
        await WriteCatalogueAsync();
        await AcceptAsync(place, day);
    }

    [When(@"^la PR n°42 est fermée sans être fusionnée$")]
    public async Task ThePullRequestIsClosed()
    {
        comparisons = VersionComparisons.None;
        await WriteCatalogueAsync();
    }

    [Given(@"^payments-team publie le guide de « ([^»]+) » de refunds\.create le " + Day + "$")]
    [When(@"^payments-team publie le guide de « ([^»]+) » de refunds\.create le " + Day + "$")]
    public async Task ThePaymentsTeamPublishes(string place, string day) => await AcceptAsync(place, day);

    [Given(@"^payments-team publie le guide du retrait de methods\.delete le " + Day + "$")]
    public async Task ThePaymentsTeamPublishesTheRemoval(string day) => await AcceptAsync(string.Empty, day);

    [Given(@"^payments-team rejette le guide de « ([^»]+) » de refunds\.create le " + Day + "$")]
    public async Task ThePaymentsTeamRejects(string place, string day)
    {
        clock.Now = At(day);
        await new RejectMigrationGuideUseCase(kept, operations, guides, clock, SignedInUser.MemberOf(Team)).HandleAsync(new RejectMigrationGuideCommand(Payments, GuideOf(place)), Token);
        await ProjectAsync();
    }

    [Given(@"^le guide publié de « ([^»]+) » de refunds\.create, relu le " + Day + @", montre avant « (.+) » et après « (.+) »$")]
    public async Task APublishedGuide(string place, string day, string before, string after) =>
        await RecordAsync(place, day, "Envoyez reason.", new MigrationCalls(new GuideExample(Reviewed, false), new CallPair(before, after)));

    [When(@"^le guide publié de « ([^»]+) » de refunds\.create, relu le " + Day + @", explique « (.+) » et montre après « (.+) »$")]
    [Given(@"^le guide publié de « ([^»]+) » de refunds\.create, relu le " + Day + @", explique « (.+) » et montre après « (.+) »$")]
    public async Task APublishedGuideExplains(string place, string day, string explanation, string after) =>
        await RecordAsync(place, day, explanation, new MigrationCalls(new GuideExample(Reviewed, false), new CallPair("Amount = 1250", after)));

    [Given(@"^le guide de « ([^»]+) » de refunds\.create, tiré (.+), est publié le " + Day + "$")]
    public async Task AGuideDrawnFrom(string place, string origin, string day)
    {
        var example = origin switch
        {
            "du trafic" => new GuideExample(FromTraffic, true),
            "d'un exemple masqué aux partenaires" => new GuideExample(Reviewed, false),
            "d'un exemple dont l'origine n'est pas connue" => new GuideExample("disparu", new GuideValues(null, false)),
            _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, null),
        };
        if (example.Name == Reviewed)
        {
            await MaskAsync(new MaskedExample(Refunds, Reviewed), PartnerMaskKind.Masking);
        }

        await RecordAsync(place, day, "Envoyez reason.", new MigrationCalls(example, new CallPair("Amount = 1250", "Reason = RefundReason.Other")));
    }

    [Given(@"^payments-team annonce la v(\S+) servie jusqu'au " + Day + "$")]
    public async Task TheEndIsAnnounced(string version, string until)
    {
        await new AnnounceServiceEndUseCase(kept, ends, clock, SignedInUser.ManagerOf(Team)).HandleAsync(new AnnounceServiceEndCommand(
            new AnnouncementId(Guid.NewGuid()), Payments, new ServiceEnd(new ApiVersion(version), DateOnly.ParseExact(until, "yyyy-MM-dd", CultureInfo.InvariantCulture))), Token);
        await ProjectAsync();
    }

    [When(@"^(Léa Martin|Ana Silva) ouvre (le portail de (?:Lumen|Norda) Bank|la page « Changements » d'acme-payments)$")]
    public async Task SomeoneOpens(string person, string page) => await ProjectAsync();

    [Then(@"^(?:elle|Léa Martin) voit un seul avis : « ([^»]+) »$")]
    [Given(@"^Léa Martin voit un seul avis : « ([^»]+) »$")]
    public async Task LeaSeesOneNotice(string notice) => Assert.Equal([notice], await NoticesAsync(Lea));

    [Then(@"^Ana Silva voit un seul avis : « ([^»]+) »$")]
    public async Task AnaSeesOneNotice(string notice) => Assert.Equal([notice], await NoticesAsync(Ana));

    [Then(@"^elle voit les avis « ([^»]+) » puis « ([^»]+) »$")]
    public async Task LeaSeesTheNotices(string first, string second) => Assert.Equal([first, second], await NoticesAsync(Lea));

    [Then(@"^(?:elle ne voit aucun avis|Léa Martin ne voit plus aucun avis)$")]
    public async Task LeaSeesNoNotice() => Assert.Empty(await NoticesAsync(Lea));

    [Then(@"^(?:elle|Ana Silva) ne voit aucun avis, et rien n'y cite acme-payments$")]
    public async Task AnaSeesNothing()
    {
        Assert.Empty(await NoticesAsync(Ana));
        Assert.DoesNotContain("acme-payments", await DocumentAsync("norda-bank") + JsonSerializer.Serialize(await HomeAsync(Ana)), StringComparison.Ordinal);
    }

    [Then(@"^la page « Changements » d'acme-payments lui répond « ([^»]+) », comme celle d'une API qui n'existe pas$")]
    public async Task ThePageIsNotFound(string text)
    {
        // Whoever the scenario speaks of: Norda Bank never had the API open, Lumen Bank no longer has.
        var person = (await NoticesAsync(Ana)).Count == 0 && (await HomeAsync(Lea)).Apis.Count > 0 ? Ana : Lea;
        var refused = await Assert.ThrowsAsync<PartnerPageNotFoundException>(() => ChangesAsync(person));
        var nowhere = await Assert.ThrowsAsync<PartnerPageNotFoundException>(() => new ReadPartnerChangesUseCase(views, person).HandleAsync(new ReadPartnerChangesQuery("acme-nowhere"), Token));
        Assert.Equal((text, text), (French.Text(refused.Message), French.Text(nowhere.Message)));
    }

    [Then(@"^la page « Changements » d'acme-payments ne lui montre aucun changement$")]
    public async Task ThePageIsEmpty() => Assert.Empty((await ChangesAsync(Lea)).Versions);

    [Then(@"^la page « Changements » d'acme-payments lui montre la v(\S+) puis la v(\S+)$")]
    public async Task ThePageShowsTheVersions(string first, string second) =>
        Assert.Equal([("2.3.0", first), ("2.3.0", second)], (await ChangesAsync(Lea)).Versions.Select(version => (version.CurrentVersion, version.ProposedVersion)));

    [Then(@"^elle lit un seul changement : « reason devient obligatoire dans refunds\.create »$")]
    public async Task SheReadsOneChange()
    {
        var change = await OnlyChangeAsync();
        Assert.Equal(("refunds.create", "request", "required", "added", "breaking"), (change.Operation, change.Change.Part, change.Change.Kind, change.Change.Sign, change.Change.Verdict));
        Assert.Equal(["body", "reason"], change.Change.Location);
        Assert.Equal("reason devient obligatoire dans refunds.create", French.Text("ui.partnerPortal.changes.required", change.Change.Location[^1], change.Operation));
    }

    [Then(@"^son guide montre avant « (.+) » et après « (.+) »$")]
    public async Task TheGuideShows(string before, string after)
    {
        var guide = (await OnlyChangeAsync()).Guide;
        Assert.Equal((before, after, "Envoyez reason."), (guide.Before, guide.After, guide.Explanation));
    }

    [Then(@"^elle lit « ([^»]+) » et « ([^»]+) »$")]
    public async Task SheReads(string reviewed, string served)
    {
        var version = Assert.Single((await ChangesAsync(Lea)).Versions);
        Assert.Equal(reviewed, French.Text("ui.partnerPortal.example.reviewed", Text(Assert.Single(version.Changes).Guide.ReviewedOn)));
        Assert.Equal(served, French.Text("ui.calendar.servedUntil", "v" + version.CurrentVersion, Text(version.ServedUntil!.Value)));
    }

    [Then(@"^le document de Lumen Bank ne porte ni « ([^»]+) », ni « ([^»]+) », ni « ([^»]+) », ni « ([^»]+) », ni « ([^»]+) »$")]
    public async Task TheDocumentHoldsNone(string team, string service, string repository, string field, string calls)
    {
        var read = await DocumentAsync("lumen-bank") + JsonSerializer.Serialize(await ChangesAsync(Lea)) + JsonSerializer.Serialize(await HomeAsync(Lea));
        Assert.Contains("CustomerRequest", read, StringComparison.Ordinal);
        Assert.All([team, service, repository, field, calls], hidden => Assert.DoesNotContain(hidden, read, StringComparison.OrdinalIgnoreCase));
    }

    [Then(@"^l'explication est (montrée|retenue) et le code est (montré|retenu)$")]
    public async Task TheGuideIsShownOrNot(string explanation, string code)
    {
        var guide = (await OnlyChangeAsync()).Guide;
        Assert.Equal((explanation == "montrée", code == "montré", code == "montré"), (guide.Explanation is not null, guide.Before is not null, guide.After is not null));
    }

    [When(@"^la plateforme importe Norda Bank avec acme-payments, que payments-team n'a pas encore confirmée$")]
    public async Task TheCompanyIsImported()
    {
        companies.Known = PartnerCompanies.Of([CompaniesKnown.Declared(LumenBank)]).Once(new PartnerCompanyImport(
            PartnerCompanyChange.Declaring(CompaniesKnown.Declared(NordaBank).Declared), Signed(), ProposedOpenings.Of([new ProposedOpening(Payments, ApiOwner.Of([new TeamSpaceId(Team)]))])));
        await ProjectAsync();
        Assert.True((await TabAsync(SignedInUser.ManagerOf(Team))).Companies.Single(opening => opening.Name == "Norda Bank").Awaiting);
    }

    [Given(@"^acme-billing est ouverte à Norda Bank seule$")]
    public async Task BillingIsOpenToNorda()
    {
        await new DecidePartnerOpeningUseCase(kept, companies, journal, clock, SignedInUser.ManagerOf("billing-team")).HandleAsync(new DecidePartnerOpeningCommand(
            new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(new ApiName("acme-billing"), NordaBank.Id), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Token);
        await ProjectAsync();
    }

    [Given(@"^Atlas Pay n'est plus une entreprise partenaire, et Norda Bank s'appelait Nordic Trust$")]
    public void TheCompaniesChanged()
    {
        var atlas = CompaniesKnown.Declared(new PartnerCompany(new PartnerCompanyId("atlas-pay"), "Atlas Pay")).Declared;
        var norda = CompaniesKnown.Declared(NordaBank).Declared;
        var before = norda.Become(new PartnerPortal("Nordic Trust", PortalAddresses.Of(new PartnerCompanyId("nordic-trust"))), norda.Federation);
        companies.Known = companies.Known
            .Once(new OrdinaryPartnerCompanyDecision(PartnerCompanyChange.Withdrawing(atlas), Signed()))
            .Once(new OrdinaryPartnerCompanyDecision(PartnerCompanyChange.Changing(before, norda), Signed()));
    }

    [Then(@"^l'explication lue par Lumen Bank est (montrée|retenue) et par Norda Bank est (montrée|retenue)$")]
    public async Task EachCompanyReadsItsOwn(string lumen, string norda)
    {
        var (lea, ana) = ((await OnlyChangeAsync()).Guide.Explanation, (await OnlyChangeAsync(Ana)).Guide.Explanation);
        Assert.Equal((lumen == "montrée", norda == "montrée"), (lea is not null, ana is not null));
    }

    [Given(@"^la PR n°42 est fusionnée le " + Day + "$")]
    [When(@"^la PR n°42 est fusionnée le " + Day + "$")]
    public async Task ThePullRequestIsMerged(string day)
    {
        comparisons = VersionComparisons.Of(comparisons.Select(comparison => comparison.MergedOn(At(day))));
        await WriteCatalogueAsync();
    }

    [Given(@"^la PR n°57 propose ensuite acme-payments v(\S+), sans changement cassant$")]
    public async Task ACompatiblePullRequestProposes(string version)
    {
        Compare(PaymentsProposal.Of(new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(57)), version, At("2026-12-21"),
            [new ChangedOperation(new OperationName(Refunds, new OperationId("refunds.create")), new OperationChanges([PaymentsProposal.Change("request", "body.note", "property", string.Empty, "added", "compatible")]))]));
        Assert.Equal(version, Assert.Single(comparisons).Versions().Proposed.Value);
        await WriteCatalogueAsync();
    }

    [Given(@"^payments-team (annonce la v2\.3\.0 servie jusqu'au 2027-03-31|n'annonce aucune fin de service), et la v(\S+) est en vigueur le " + Day + "$")]
    public async Task TheVersionInForceIs(string end, string version, string day)
    {
        if (end.StartsWith("annonce", StringComparison.Ordinal))
        {
            await TheEndIsAnnounced("2.3.0", "2027-03-31");
        }

        (clock.Now, inForce) = (At(day), version);
        await WriteCatalogueAsync();
    }

    [Then(@"^Léa Martin (voit|ne voit plus) l'avis du " + Day + "$")]
    public async Task LeaStillSeesTheNotice(string sees, string day)
    {
        Assert.Equal(sees == "voit" ? [$"Changement cassant sur acme-payments · refunds.create · {day}"] : [], await NoticesAsync(Lea));
        Assert.Equal(sees == "voit" ? ["3.0.0"] : [], (await ChangesAsync(Lea)).Versions.Select(version => version.ProposedVersion));
    }

    [Given(@"^la page « Changements » d'acme-payments (dit) à Léa Martin que la v3\.0\.0 est proposée$")]
    [Then(@"^la page « Changements » d'acme-payments (ne dit plus) que la v3\.0\.0 est proposée$")]
    public async Task ThePageTellsAProposal(string tells)
    {
        await ProjectAsync();
        var version = Assert.Single((await ChangesAsync(Lea)).Versions);
        Assert.Equal(("3.0.0", tells == "dit"), (version.ProposedVersion, version.Proposed));
    }

    [Given(@"^Nadia a créé l'espace « (\S+) », affiché « ([^»]+) », puis l'a renommé « ([^»]+) »$")]
    public async Task NadiaCreatesThenRenames(string space, string name, string renamed)
    {
        await DecideAsync(SpaceStep.Creation, space, name);
        await DecideAsync(SpaceStep.Renaming, space, renamed);
        await ProjectAsync();
    }

    private Task DecideAsync(SpaceStep step, string space, string name) => spaces.RecordAsync(
        new RoleDecisionId(Guid.NewGuid()), new SpaceDecision(new SpaceChange(step, NamedSpace.Typed(space, name)), new RoleTrace("Nadia", clock.Now)), Token);

    [When(@"^(les espaces d'équipe|les appels d'acme-billing|les décisions sur les espaces|les décisions d'une version suivante sur les espaces) ne se lisent plus$")]
    public async Task TheNamesAreNotRead(string source)
    {
        teams.Unreadable = source == "les espaces d'équipe";
        await (source switch
        {
            "les appels d'acme-billing" => DamageCallsOfAsync("acme-billing"),
            "les décisions sur les espaces" => WriteSpacesAsync("{ torn"),
            "les décisions d'une version suivante sur les espaces" => WriteSpacesAsync("""{"id":"1","step":"archived","space":"reglements"}"""),
            _ => Task.CompletedTask,
        });
        await ProjectAsync();
    }

    private async Task WriteSpacesAsync(string line)
    {
        Directory.CreateDirectory(Path.Combine(directory, ".access"));
        await File.WriteAllTextAsync(Path.Combine(directory, ".access", "spaces.jsonl"), line + "\n", Token);
    }

    [When(@"^les appels d'(acme-legacy), qui n'est plus au catalogue, ne se lisent plus$")]
    public async Task TheCallsOfARemovedApiAreNotRead(string api)
    {
        await DamageCallsOfAsync(api);
        await ProjectAsync();
    }

    private async Task DamageCallsOfAsync(string api)
    {
        var before = Directory.GetFiles(directory, "*.json", SearchOption.AllDirectories);
        await operations.WriteAsync(ApiIdentity.Of(api, "2.3.0"), new CatalogueOperationDescription([]), new OperationsTraffic(clock.Now, []), [], Token);
        await File.WriteAllTextAsync(Assert.Single(Directory.GetFiles(directory, "*.json", SearchOption.AllDirectories).Except(before)), "{", Token);
    }

    [Given(@"^Inès lit dans l'onglet « Partenaires » que (\d+) changements? publiés? (?:n'est pas lu|ne sont pas lus) en entier$")]
    [Then(@"^Inès lit dans l'onglet « Partenaires » que (\d+) changements? publiés? (?:n'est pas lu|ne sont pas lus) en entier$")]
    public async Task InesReadsHowMany(int withheld) => Assert.Equal(withheld, (await TabAsync(SignedInUser.ManagerOf(Team))).GuidesWithheld);

    [Then(@"^Inès ne lit aucun changement retenu dans l'onglet « Partenaires »$")]
    public async Task InesReadsNone() => await InesReadsHowMany(0);

    [Then(@"^Karim, de checkout-team, ne lit pas ce nombre$")]
    public async Task KarimDoesNot() => Assert.Equal(0, (await TabAsync(SignedInUser.MemberOf("checkout-team"))).GuidesWithheld);

    private static PartnerSignature Signed() => new(new PartnerDeclarationId(Guid.NewGuid()), new PartnerDecisionTrace(new PartnerDecider("Nadia"), At("2026-12-01")));

    private static CatalogueField Field(string name, string place) => new(name, place, new CatalogueFieldType("string", null, null, null), false, NoRule);

    private static ImportedExampleRequest Request(string operation, string example, string body) =>
        new(operation, example, operation.Split(' ')[0], operation.Split(' ')[1].Replace("{id}", "m-1", StringComparison.Ordinal), string.Empty, new Dictionary<string, string>(), body);

    private DeliveredApiExample Delivered(string operation, string example, string technique) => new(
        new ExampleOfOperation(new OperationKey(operation), example),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer(technique, "201"), new ValueList<string>(["contract"])),
            new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", clock.Now.AddDays(-1)), clock.Now.AddDays(-1)), new ExampleReplay(ReplayOutcome.Passed, clock.Now.AddHours(-1)))));

    private async Task WriteCatalogueAsync()
    {
        await catalogue.WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of(
        [
            Entry("acme-payments", Team, version: inForce).ExaminedAs(ApiExamples.Of(
                [Delivered(Refunds.Value, Reviewed, "nominal"), Delivered(Refunds.Value, FromTraffic, "traffic"), Delivered("DELETE /methods/{id}", "retrait", "nominal")])),
            .. entries,
        ], []), new CataloguePass(clock.Now, comparisons)), Token);
        await ProjectAsync();
    }

    private static CatalogueEntry Entry(string api, string team, RepositoryName? repository = null, string version = "2.3.0") =>
        new(new ServedApi(ApiIdentity.Of(api, version), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportOrigin(new ImportDate(null), repository)));

    private async Task MakePrivateAsync(string api, string team)
    {
        await new ChooseApiVisibilityUseCase(kept, visibilities, clock, SignedInUser.ManagerOf(team))
            .HandleAsync(new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), new ApiName(api), ApiVisibility.Private, "Inès"), Token);
        await ProjectAsync();
    }

    private MigrationGuideId GuideOf(string place) => comparisons
        .SelectMany(comparison => comparison.Outcome.Findings.Operations.SelectMany(operation => operation.Changes.Select(change => (Comparison: comparison, Change: new NamedChange(operation.Name, change)))))
        .Where(named => string.Join('.', named.Change.Change.Site.Place.Location) == place)
        .Select(named => MigrationGuideId.Of(named.Comparison, named.Change)).First();

    private async Task AcceptAsync(string place, string day)
    {
        clock.Now = At(day);
        await new AcceptMigrationGuideUseCase(kept, operations, guides, clock, SignedInUser.MemberOf(Team))
            .HandleAsync(new AcceptMigrationGuideCommand(Payments, GuideOf(place), new GuideExplanation("Adaptez chaque appel.")), Token);
        await ProjectAsync();
    }

    private async Task RecordAsync(string place, string day, string explanation, MigrationCalls calls)
    {
        await guides.RecordAsync(Payments, new MigrationGuideReview(GuideOf(place), new GuideVerdict(new GuideReviewer(new TeamSpaceId(Team), At(day)), new PublishedGuide(new GuideExplanation(explanation), calls))), Token);
        await ProjectAsync();
    }

    private async Task DecideAsync(string company, PartnerDecisionKind kind)
    {
        await new DecidePartnerOpeningUseCase(kept, companies, journal, clock, SignedInUser.ManagerOf(Team)).HandleAsync(new DecidePartnerOpeningCommand(
            new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Payments, company == "Lumen Bank" ? LumenBank.Id : NordaBank.Id), kind), new PartnerDecider("Inès")), Token);
        await ProjectAsync();
    }

    private async Task MaskAsync(MaskedPart part, PartnerMaskKind kind)
    {
        await new DecidePartnerMaskUseCase(kept, operations, journal, clock, SignedInUser.ManagerOf(Team))
            .HandleAsync(new DecidePartnerMaskCommand(new PartnerDecisionId(Guid.NewGuid()), Payments, part, kind, new PartnerDecider("Inès")), Token);
        await ProjectAsync();
    }

    /// <summary>What a pass of the catalogue keeps of this comparison, beside those it kept before.</summary>
    private void Compare(VersionComparison comparison) => comparisons = VersionComparisons.KeptOf([.. comparisons, comparison], comparisons);

    /// <summary>What the pass of the partner views reads, beside the names Team context knows and those of the spaces created.</summary>
    private IPartnerContentSources Sources => PartnerContentOf.Of(operations, guides, ends, teams, new GivenSpaceNames(spaces, _ => { }));

    private async Task ProjectAsync() =>
        await new ProjectPartnerCataloguesUseCase(kept, Sources, journal, companies, views).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token);

    private Task<PartnerOpeningsViewModel> TabAsync(IUserAuthorization person) =>
        new ReadPartnerOpeningsUseCase(kept, Sources, companies, journal, person).HandleAsync(new ReadPartnerOpeningsQuery(Payments), Token);

    /// <summary>The partner companies, seeded, and what the journal decided about them since.</summary>
    private sealed class CompaniesKnown : IPartnerCompaniesGateway
    {
        internal PartnerCompanies Known { get; set; } = PartnerCompanies.Of([Declared(LumenBank), Declared(NordaBank)]);

        internal static PartnerDeclaration Declared(PartnerCompany company) => new(new FederatedCompany(company, new PartnerFederation(PartnerIssuer.Of($"https://sso.{company.Id.Value}.example"), null)), null);

        public Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Known);
    }

    private Task<PartnerCatalogueViewModel> HomeAsync(IUserAuthorization person) =>
        new ReadPartnerCatalogueUseCase(views, companies, person).HandleAsync(new ReadPartnerCatalogueQuery(), Token);

    /// <summary>« Changement cassant sur acme-payments · refunds.create · 2026-12-15 », as the home page writes each notice.</summary>
    private async Task<IReadOnlyList<string>> NoticesAsync(IUserAuthorization person) =>
        [.. (await HomeAsync(person)).Notices.Select(notice => French.Text("ui.partnerPortal.notice", notice.Api, notice.Operation, Text(notice.PublishedOn)))];

    private Task<PartnerChangesViewModel> ChangesAsync(IUserAuthorization person) =>
        new ReadPartnerChangesUseCase(views, person).HandleAsync(new ReadPartnerChangesQuery(Payments.Value), Token);

    private async Task<PartnerChangeViewModel> OnlyChangeAsync(IUserAuthorization? person = null) => Assert.Single(Assert.Single((await ChangesAsync(person ?? Lea)).Versions).Changes);

    private Task<string> DocumentAsync(string company) => File.ReadAllTextAsync(Path.Combine(directory, ".catalogue", "partners", company + ".json"), Token);

    private static string Text(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateTimeOffset At(string day) => DateTimeOffset.ParseExact(day + " 09:30", "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
