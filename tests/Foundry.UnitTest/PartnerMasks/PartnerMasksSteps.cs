using Foundry.UnitTest.AgentCards;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.PartnerOpenings;
using Foundry.UnitTest.Visibility;
using Reqnroll;

// Bindings of partner-masks.feature: what the owner team masks from the partners, at the use-case level (EP-006-S03, FR-602,
// NFR-07). The internal view a pass kept, the operations kept beside it, the journal of the visibility, the one journal of the
// openings and of the masks, the views of the partner companies and the public view are the real file adapters, in a temporary
// directory. After each decision the views are written again, as the entry point does; what a partner reads is read back from
// them. The lines and the refusals are written with the product's French labels (MessageBundle); the dates are read in UTC.
namespace Foundry.UnitTest.PartnerMasks;

[Binding]
[Scope(Tag = "partner-masks")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PartnerMasksSteps : IDisposable
{
    private const string Minute = "yyyy-MM-dd HH:mm";
    private const string Team = "payments-team";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly MessagesOperationContextWording Wording = new();
    private static readonly JsonSerializerOptions AsAnswered = new(JsonSerializerDefaults.Web) { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly PartnerCompany OrionCredit = new(new PartnerCompanyId("orion-credit"), "Orion Credit");
    private static readonly ApiName Payments = new("acme-payments");
    private static readonly CatalogueFieldRules NoRule = new([], null, null, null, null, null, null, null);
    private static readonly IUserAuthorization Lea = PartnerUser.Of(LumenBank.Id.Value);

    private readonly string directory = Path.Combine(Path.GetTempPath(), "foundry-partner-masks-" + Guid.NewGuid().ToString("N"));
    private readonly PassTime clock = new() { Now = At("2026-12-13", "09:00") };
    private readonly PartnersOf companies = new(LumenBank, OrionCredit);
    private readonly FileCatalogueStore catalogue;
    private readonly FileVisibilityJournal visibilities;
    private readonly VisibleKeptCatalogue kept;
    private readonly FileApiOperationsStore operations;
    private readonly FilePartnerDecisionJournal journal;
    private readonly FilePartnerCatalogueStore views;
    private readonly FilePublicCatalogueStore open;
    private readonly List<DeliveredApiExample> examples = [];
    private string? refusal;

    public PartnerMasksSteps()
    {
        catalogue = new FileCatalogueStore(directory);
        visibilities = new FileVisibilityJournal(directory);
        kept = new VisibleKeptCatalogue(catalogue, visibilities);
        operations = new FileApiOperationsStore(directory);
        journal = new FilePartnerDecisionJournal(directory);
        views = new FilePartnerCatalogueStore(directory);
        open = new FilePublicCatalogueStore(directory);
    }

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Given(@"^Lumen Bank et Orion Credit sont des entreprises partenaires de la plateforme$")]
    public async Task TheCompaniesAreDeclared() =>
        Assert.Equal(["Lumen Bank", "Orion Credit"], (await companies.ReadAsync(Token)).Select(declared => declared.Declared.Company.Name));

    [Given(@"^acme-payments v2\.3\.0 de payments-team décrit payments\.get, refunds\.create, methods\.list et methods\.delete$")]
    public async Task AcmePaymentsIsDescribed() =>
        await ServeAsync("2.3.0", [PaymentsGet, RefundsCreate(internalNoteRequired: false), MethodsList, MethodsDelete("DELETE /methods/{id}", "id")]);

    [Given(@"^les exemples relus et rejoués de refunds\.create « ([^»]+) » \((\d+)\), « ([^»]+) » \((\d+)\) et « ([^»]+) » \((\d+)\)$")]
    public async Task TheExamplesOfRefundsCreate(string first, string firstStatus, string second, string secondStatus, string third, string thirdStatus)
    {
        Deliver(first, firstStatus);
        Deliver(second, secondStatus);
        Deliver(third, thirdStatus);
        await WriteCatalogueAsync("2.3.0");
    }

    [Given(@"^Inès, de payments-team, a ouvert acme-payments à Lumen Bank le (\S+) à (\S+)$")]
    public async Task InesOpened(string day, string time) => await OpenAsync(LumenBank, day, time);

    [When(@"^Inès, de payments-team, ouvre acme-payments à Orion Credit le (\S+) à (\S+)$")]
    public async Task InesOpensToOrion(string day, string time) => await OpenAsync(OrionCredit, day, time);

    [Given(@"^acme-payments est publique$")]
    public async Task AcmePaymentsIsPublic() =>
        await new ChooseApiVisibilityUseCase(kept, visibilities, clock, new SignedInUser([new TeamSpaceId(Team)], administrator: true) { Manages = true })
            .HandleAsync(new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), Payments, ApiVisibility.Public, "Inès"), Token);

    [Given(@"^Inès, de payments-team, (masque|lève le masque de) l'opération « ([^»]+) » le (\S+) à (\S+)$")]
    [When(@"^Inès, de payments-team, (masque|lève le masque de) l'opération « ([^»]+) » le (\S+) à (\S+)$")]
    [Then(@"^Inès, de payments-team, (masque|lève le masque de) l'opération « ([^»]+) » le (\S+) à (\S+)$")]
    public async Task InesDecidesOfAnOperation(string move, string operation, string day, string time) =>
        await DecideAsync(new MaskedOperation(new OperationKey(operation)), KindOf(move), day, time);

    [Given(@"^Inès, de payments-team, masque le champ « ([^»]+) » de la réponse (\d+) de « ([^»]+) » le (\S+) à (\S+)$")]
    [When(@"^Inès, de payments-team, masque le champ « ([^»]+) » de la réponse (\d+) de « ([^»]+) » le (\S+) à (\S+)$")]
    public async Task InesMasksAFieldOfAResponse(string field, string status, string operation, string day, string time) =>
        await DecideAsync(FieldOf(operation, "response " + status, field), PartnerMaskKind.Masking, day, time);

    [Given(@"^Inès, de payments-team, masque le champ « ([^»]+) » de la requête de « ([^»]+) » le (\S+) à (\S+)$")]
    [When(@"^Inès, de payments-team, masque le champ « ([^»]+) » de la requête de « ([^»]+) » le (\S+) à (\S+)$")]
    public async Task InesMasksAFieldOfTheRequest(string field, string operation, string day, string time) =>
        await DecideAsync(FieldOf(operation, "body", field), PartnerMaskKind.Masking, day, time);

    [When(@"^Inès, de payments-team, masque l'exemple « ([^»]+) » de « ([^»]+) » le (\S+) à (\S+)$")]
    public async Task InesMasksAnExample(string example, string operation, string day, string time) =>
        await DecideAsync(new MaskedExample(new OperationKey(operation), example), PartnerMaskKind.Masking, day, time);

    [When(@"^Inès, de payments-team, tente de masquer le champ « ([^»]+) » à la place « ([^»]+) » de « ([^»]+) »$")]
    public async Task InesTriesToMaskAField(string field, string place, string operation) =>
        await TryAsync(() => DecideAsync(FieldOf(operation, place, field), PartnerMaskKind.Masking, "2026-12-14", "10:05"));

    [When(@"^Karim, (?:de )?((?:Lecteur de )?\S+), tente de masquer l'opération « ([^»]+) »$")]
    public async Task KarimTries(string team, string operation) => await TryAsync(() => DecideAsync(new MaskedOperation(new OperationKey(operation)), "Karim", SignedInUser.Described(team), journal));

    [When(@"^Léa, de Lumen Bank, tente de masquer l'opération « ([^»]+) »$")]
    public async Task LeaTries(string operation) => await TryAsync(() => DecideAsync(new MaskedOperation(new OperationKey(operation)), "Léa", Lea, journal));

    [When(@"^Inès et Lucas, de payments-team, masquent au même instant l'opération « ([^»]+) »$")]
    public async Task TwoPeopleMaskAtOnce(string operation)
    {
        var part = new MaskedOperation(new OperationKey(operation));
        // Each reads the journal before the other wrote in it.
        var together = new ReadTogether(journal, 2);
        await Task.WhenAll(DecideAsync(part, "Inès", SignedInUser.ManagerOf(Team), together), DecideAsync(part, "Lucas", SignedInUser.ManagerOf(Team), together));
        Assert.Equal(2, together.Recorded);
    }

    [When(@"^acme-payments passe en v3\.0\.0, où methods\.delete devient « ([^»]+) » et internalNote est requis$")]
    public async Task ANewVersionRenames(string operation) =>
        await ServeAsync("3.0.0", [PaymentsGet, RefundsCreate(internalNoteRequired: true), MethodsList, MethodsDelete(operation, "methodId")]);

    [When(@"^acme-payments passe en v3\.0\.0, sans methods\.delete$")]
    public async Task ANewVersionWithout() => await ServeAsync("3.0.0", [PaymentsGet, RefundsCreate(internalNoteRequired: false), MethodsList]);

    [When(@"^acme-payments passe en v3\.0\.0, où internalNote est un paramètre de l'adresse de refunds\.create$")]
    public async Task ANewVersionMovesTheNote() =>
        await ServeAsync("3.0.0", [PaymentsGet, RefundsCreate(internalNoteRequired: false, notePlace: "query"), MethodsList, MethodsDelete("DELETE /methods/{id}", "id")]);

    [Given(@"^Léa trouve « (\S+) » au portail partenaire, un champ de refunds\.create$")]
    public async Task LeaFindsAField(string term)
    {
        var found = Assert.Single((await SearchAsync(term)).Results);
        Assert.Equal((CatalogueSearchResultKind.Field, "acme-payments", "refunds.create", term), (found.Kind, found.Api.Name, found.Operation, found.Field));
    }

    [Given(@"^Léa lit la description « ([^»]+) » d'acme-payments$")]
    public async Task LeaReadsTheDescriptionOfTheApi(string description) => Assert.Equal(description, (await ApiPageAsync()).Description);

    [Given(@"^Léa lit sur la page de payments\.get la description « ([^»]+) »$")]
    public async Task LeaReadsTheDescriptionOfAnOperation(string description) => Assert.Equal(description, (await PageAsync("payments.get", Lea)).Description);

    [Then(@"^la page d'acme-payments que lit Léa n'a plus de description$")]
    public async Task TheApiHasNoDescription() => Assert.Null((await ApiPageAsync()).Description);

    [Then(@"^celle de methods\.list reste « ([^»]+) »$")]
    public async Task TheOtherDescriptionStays(string description) => Assert.Equal(description, (await PageAsync("methods.list", Lea)).Description);

    [Then(@"^le journal de décisions d'acme-payments porte la ligne « (.+) »$")]
    public async Task TheJournalShows(string line)
    {
        var tab = await TabAsync();
        Assert.Equal(line, Line(tab.MaskDecisions[0]));
        Assert.Equal(PartnerDecisionKind.Opening, Assert.Single(tab.Decisions).Kind);
    }

    [Then(@"^le journal de décisions de payments-team porte la ligne « (.+) »$")]
    public async Task TheJournalOfTheTeamShows(string line)
    {
        var listed = await new ListTeamPartnerDecisionsUseCase(kept, companies, journal, NoRecettes.Instance, SignedInUser.MemberOf(Team))
            .HandleAsync(new ListTeamPartnerDecisionsQuery(new TeamSpaceId(Team)), Token);
        var decision = Assert.Single(listed.Masks);
        Assert.Equal(line, decision.By + " " + French.Text(decision.Kind == PartnerMaskKind.Masking ? "ui.overview.log.partner_masking" : "ui.overview.log.partner_lifting", Said(decision.Mask), decision.Api.Value)
            + " · " + decision.At.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        Assert.Single(listed.Decisions);
    }

    [Then(@"^le journal de décisions d'acme-payments ne porte qu'une ligne de masque$")]
    public async Task TheJournalShowsOneMask() => Assert.Single((await TabAsync()).MaskDecisions);

    [Then(@"^l'onglet d'acme-payments montre methods\.delete parmi ce qui est masqué, et ne propose plus de le masquer$")]
    public async Task TheTabShowsTheMask()
    {
        var tab = await TabAsync();
        var mask = Assert.Single(tab.Masks);
        Assert.Equal((new PartnerMaskViewModel("DELETE /methods/{id}", "methods.delete", null, null), PartnerMaskStanding.Hiding), (mask.Mask, mask.Standing));
        Assert.Equal(["payments.get", "refunds.create", "methods.list"], tab.Maskable.Select(operation => operation.Name));
    }

    [Then(@"^l'onglet d'acme-payments dit à Inès que « (\S+) » est désormais requis$")]
    public async Task TheTabTellsRequired(string field) =>
        Assert.Equal(PartnerMaskStanding.Required, Assert.Single((await TabAsync()).Masks, mask => mask.Mask.Field?.Path == field).Standing);

    [Then(@"^l'onglet d'acme-payments dit à Inès que le masque de « (\S+) » cache encore le champ$")]
    public async Task TheTabTellsHiding(string field) =>
        Assert.Equal(PartnerMaskStanding.Hiding, Assert.Single((await TabAsync()).Masks, mask => mask.Mask.Field?.Path == field).Standing);

    [Then(@"^l'onglet d'acme-payments dit à Inès que le masque de methods\.delete est sans objet$")]
    public async Task TheTabTellsAbsent()
    {
        var mask = Assert.Single((await TabAsync()).Masks);
        Assert.Equal(("methods.delete", PartnerMaskStanding.Absent), (mask.Mask.Name, mask.Standing));
    }

    [Then(@"^rien n'est masqué dans acme-payments$")]
    public async Task NothingIsMasked() => Assert.Empty((await TabAsync()).Masks);

    [Then(@"^le masque est refusé avec « (.+) »$")]
    public void TheMaskIsRefused(string text)
    {
        Assert.Contains(text, refusal, StringComparison.Ordinal);
        refusal = null;
    }

    [Then(@"^ni la page ni le Markdown de payments\.get que lit Léa ne portent « (\S+) »$")]
    public async Task NeitherThePageNorTheMarkdownCarries(string text)
    {
        var page = await PageAsync("payments.get", Lea);
        Assert.DoesNotContain(text, Answered(page), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(text, Markdown(page), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(["id"], page.Fields.Select(field => field.Name));
    }

    [Then(@"^la page de refunds\.create que lit Léa ne montre que les champs « ([^»]+) »$")]
    public async Task ThePageShowsTheFields(string fields)
    {
        var page = await PageAsync("refunds.create", Lea);
        Assert.Equal(fields.Split(", "), page.Fields.Select(field => field.Name));
    }

    [Then(@"^Léa ne trouve rien pour « (\S+) », comme pour « (\S+) »$")]
    public async Task LeaFindsNothing(string term, string nowhere) =>
        Assert.Equal((Answered(await SearchAsync(nowhere)), 0), (Answered(await SearchAsync(term)), (await SearchAsync(term)).Total));

    [Then(@"^la page et le Markdown de refunds\.create que lit Léa montrent « ([^»]+) » et « ([^»]+) »$")]
    public async Task TheOtherExamplesStay(string first, string second)
    {
        var page = await PageAsync("refunds.create", Lea);
        Assert.Equal([first, second], page.Examples.Select(example => example.Example));
        Assert.All([first, second], example => Assert.Contains(example, Markdown(page), StringComparison.Ordinal));
    }

    [Then(@"^ni l'un ni l'autre ne montre « ([^»]+) »$")]
    public async Task NeitherShows(string example)
    {
        var page = await PageAsync("refunds.create", Lea);
        Assert.DoesNotContain(example, Answered(page), StringComparison.Ordinal);
        Assert.DoesNotContain(example, Markdown(page), StringComparison.Ordinal);
    }

    [Then(@"^la page et le Markdown de methods\.delete répondent « ([^»]+) » à Léa, comme ceux de methods\.purge$")]
    public async Task TheOperationIsNotFound(string notFound)
    {
        foreach (var operation in (string[])["methods.delete", "DELETE /methods/{id}", "DELETE /payment-methods/{methodId}", "methods.purge"])
        {
            var refused = await Assert.ThrowsAsync<PartnerPageNotFoundException>(async () => Markdown(await PageAsync(operation, Lea)));
            Assert.Equal(notFound, French.Text(refused.Message));
        }
    }

    [Then(@"^ni l'index du portail partenaire ni la page d'acme-payments ne citent « ([^»]+) » ni « ([^»]+) »$")]
    public async Task NeitherTheIndexNorTheApiCites(string first, string second)
    {
        var index = await new WritePartnerIndexUseCase(views, companies, Lea, Wording).HandleAsync(new WritePartnerIndexQuery(Language.French), Token);
        Assert.Contains("methods.list", index, StringComparison.Ordinal);
        var page = Answered(await ApiPageAsync());
        Assert.All([first, second], text => Assert.DoesNotContain(text, index + page, StringComparison.Ordinal));
    }

    [Then(@"^une personne d'Orion Credit lit methods\.list et obtient « ([^»]+) » pour methods\.delete$")]
    public async Task APersonOfOrion(string notFound)
    {
        var orion = PartnerUser.Of(OrionCredit.Id.Value);
        Assert.Equal("methods.list", (await PageAsync("methods.list", orion)).Operation);
        var refused = await Assert.ThrowsAsync<PartnerPageNotFoundException>(() => PageAsync("methods.delete", orion));
        Assert.Equal(notFound, French.Text(refused.Message));
    }

    [Then(@"^Léa trouve « (\S+) » au portail partenaire et en lit la page$")]
    public async Task LeaFindsTheOperation(string operation)
    {
        Assert.Contains((await SearchAsync(operation)).Results, found => found.Operation == operation && found.Kind == CatalogueSearchResultKind.Operation);
        Assert.Equal(operation, (await PageAsync(operation, Lea)).Operation);
    }

    [Then(@"^le Markdown d'acme-payments lu sans connexion ne cite ni « (\S+) » ni « (\S+) »$")]
    public async Task ThePublicMarkdownCitesNeither(string first, string second)
    {
        var read = await new ReadPublicApiUseCase(open).HandleAsync(new ReadPublicApiQuery(Payments), Token);
        var markdown = new WritePublicApiContextUseCase(Wording).Handle(new WritePublicApiContextQuery(read, Language.French));
        Assert.Contains("refunds.create", markdown, StringComparison.Ordinal);
        Assert.Contains("currency", markdown, StringComparison.Ordinal);
        Assert.All([first, second, "/methods/{id}"], text => Assert.DoesNotContain(text, markdown, StringComparison.Ordinal));
    }

    [Then(@"^la page, le Markdown et la recherche internes de payments-team montrent toujours methods\.delete et internalNote$")]
    public async Task TheInternalViewIsUnchanged()
    {
        var read = new ReadApiOperationUseCase(kept, operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), null, SignedInUser.MemberOf(Team));
        var page = await read.HandleAsync(new ReadApiOperationQuery(Payments, "refunds.create"), Token);
        Assert.Contains("methods.delete", page.Operations.Select(operation => operation.Operation));
        var markdown = new WriteOperationContextUseCase(Wording).Handle(new WriteOperationContextQuery(page, Language.French));
        Assert.Contains("internalNote", markdown, StringComparison.Ordinal);
        var search = new SearchCatalogueUseCase(kept, SearchedIn.Of(operations), NoAgentCards.Instance, new AgentCardReader(), SignedInUser.MemberOf(Team));
        Assert.NotEmpty((await search.HandleAsync(new SearchCatalogueQuery("methods.delete"), Token)).Results);
        Assert.NotEmpty((await search.HandleAsync(new SearchCatalogueQuery("internalNote"), Token)).Results);
    }

    private static CatalogueOperation PaymentsGet => new("GET /payments/{id}", "payments.get", "Paiements", [Field("id", "path", required: true)])
    {
        Description = "Lit un paiement, avec son internalRiskScore.",
    };

    private static CatalogueOperation MethodsList => new("GET /methods", "methods.list", "Moyens", []) { Description = "Liste les moyens de paiement." };

    private static CatalogueOperation MethodsDelete(string key, string parameter) => new(key, "methods.delete", "Moyens", [Field(parameter, "path", required: true)]);

    private static CatalogueOperation RefundsCreate(bool internalNoteRequired, string notePlace = "body") => new("POST /refunds", "refunds.create", "Remboursements",
    [
        Field("amount", "body", required: true), Field("currency", "body", required: false), Field("customer", "body", required: false),
        Field("customer.email", "body", required: true), Field("customer.segment", "body", required: false), Field("internalNote", notePlace, internalNoteRequired),
    ]);

    private static CatalogueField Field(string name, string place, bool required) => new(name, place, new CatalogueFieldType("string", null, null, null), required, NoRule);

    private static MaskedField FieldOf(string operation, string place, string field) => new(new OperationKey(operation), new FieldSpot(place, field));

    private static PartnerMaskKind KindOf(string move) => move == "masque" ? PartnerMaskKind.Masking : PartnerMaskKind.Lifting;

    private void Deliver(string example, string status) =>
        examples.Add(new DeliveredApiExample(
            new ExampleOfOperation(new OperationKey("POST /refunds"), example),
            new ExampleTrace(new ExampleMaking(new ExampleAnswer("boundary-values", status), new ValueList<string>(["contract"])),
                new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Lucas", clock.Now.AddDays(-1)), clock.Now.AddDays(-1)), new ExampleReplay(ReplayOutcome.Passed, clock.Now.AddHours(-1))))));

    private async Task ServeAsync(string version, IReadOnlyList<CatalogueOperation> described)
    {
        await operations.WriteAsync(ApiIdentity.Of(Payments.Value, version), new CatalogueOperationDescription(described)
        {
            Description = "Les paiements. Utilisez methods.delete pour retirer un moyen de paiement.",
            Answers = [new CatalogueAnswer("GET /payments/{id}", "200", ["id", "internalRiskScore"])],
        }, new OperationsTraffic(clock.Now, []), [], Token);
        await WriteCatalogueAsync(version);
        await ProjectAsync();
    }

    private async Task WriteCatalogueAsync(string version) => await catalogue.WriteAsync(InternalCatalogue.Of([
        new CatalogueEntry(new ServedApi(ApiIdentity.Of(Payments.Value, version), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(Team)]), new ImportDate(null)))
            .ExaminedAs(ApiExamples.Of(examples)),
    ], clock.Now), Token);

    private async Task OpenAsync(PartnerCompany company, string day, string time)
    {
        clock.Now = At(day, time);
        await new DecidePartnerOpeningUseCase(kept, companies, journal, clock, SignedInUser.ManagerOf(Team))
            .HandleAsync(new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Payments, company.Id), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Token);
        await ProjectAsync();
    }

    private async Task DecideAsync(MaskedPart part, PartnerMaskKind kind, string day, string time)
    {
        clock.Now = At(day, time);
        await DecideAsync(part, "Inès", SignedInUser.ManagerOf(Team), journal, kind);
        await ProjectAsync();
    }

    private async Task DecideAsync(MaskedPart part, string by, IUserAuthorization user, IPartnerDecisionJournalGateway decisions, PartnerMaskKind kind = PartnerMaskKind.Masking) =>
        await new DecidePartnerMaskUseCase(kept, operations, decisions, clock, user)
            .HandleAsync(new DecidePartnerMaskCommand(new PartnerDecisionId(Guid.NewGuid()), Payments, part, kind, new PartnerDecider(by)), Token);

    /// <summary>The views written again after a decision, as the entry point has them.</summary>
    private async Task ProjectAsync()
    {
        await new ProjectPartnerCataloguesUseCase(kept, PartnerContentOf.Of(operations), journal, companies, views).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token);
        await new ProjectPublicCatalogueUseCase(kept, PublicContentOf.Of(operations), visibilities, journal, open).HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), Token);
    }

    private async Task TryAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (PartnerOpeningReservedToOwnerTeamException refused)
        {
            refusal = French.Text(refused.Message, refused.Api.Value);
        }
        catch (PartnersManagementMissingException refused)
        {
            refusal = French.Text(refused.Message, refused.TeamSpace);
        }
        catch (PartnerMaskTargetUnknownException refused)
        {
            refusal = French.Text(refused.Message, refused.Operation);
        }
        catch (PartnerMaskRequiredFieldException refused)
        {
            refusal = French.Text(refused.Message, refused.Field, refused.Operation);
        }
    }

    private async Task<PartnerOpeningsViewModel> TabAsync() =>
        await new ReadPartnerOpeningsUseCase(kept, PartnerContentOf.Of(operations), companies, journal, SignedInUser.ManagerOf(Team)).HandleAsync(new ReadPartnerOpeningsQuery(Payments), Token);

    private async Task<PartnerApiPageViewModel> ApiPageAsync() => await new ReadPartnerApiUseCase(views, Lea).HandleAsync(new ReadPartnerApiQuery(Payments.Value), Token);

    private async Task<PartnerOperationViewModel> PageAsync(string operation, IUserAuthorization user) =>
        await new ReadPartnerOperationUseCase(views, user).HandleAsync(new ReadPartnerOperationQuery(Payments.Value, operation), Token);

    private async Task<PartnerSearchViewModel> SearchAsync(string term) =>
        await new SearchPartnerCatalogueUseCase(views, Lea).HandleAsync(new SearchPartnerCatalogueQuery(term), Token);

    private static string Markdown(PartnerOperationViewModel page) => new WritePartnerOperationContextUseCase(Wording).Handle(new WritePartnerOperationContextQuery(page, Language.French));

    private static string Answered<T>(T read) => JsonSerializer.Serialize(read, AsAnswered);

    /// <summary>« Inès · masque methods.delete · 2026-12-14 10:05 », as the tab writes it.</summary>
    private static string Line(PartnerMaskDecisionViewModel decision) =>
        French.Text(decision.Kind == PartnerMaskKind.Masking ? "ui.partners.mask.decision.masking" : "ui.partners.mask.decision.lifting",
            decision.By, Said(decision.Mask), decision.At.ToString(Minute, CultureInfo.InvariantCulture));

    /// <summary>What a mask hides, in words: « internalRiskScore de payments.get (réponse 200) ».</summary>
    private static string Said(PartnerMaskViewModel mask) => mask switch
    {
        { Field: { Status: { } status } field } => French.Text("ui.partners.mask.response", field.Path, mask.Name, status),
        { Field: { } field } => French.Text("ui.partners.mask.request", field.Path, mask.Name),
        { Example: { } example } => French.Text("ui.partners.mask.example", example, mask.Name),
        _ => mask.Name,
    };

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, Minute, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>The journal of people who decide at once: none writes before all have read.</summary>
    private sealed class ReadTogether(IPartnerDecisionJournalGateway journal, int people) : IPartnerDecisionJournalGateway
    {
        private readonly TaskCompletionSource everyoneRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int read;
        private int recorded;

        public int Recorded => recorded;

        public Task<PartnerDecisions> ReadAsync(CancellationToken cancellationToken) => journal.ReadAsync(cancellationToken);

        public async Task<PartnerMaskDecisions> ReadMasksAsync(CancellationToken cancellationToken)
        {
            var decisions = await journal.ReadMasksAsync(cancellationToken);
            if (Interlocked.Increment(ref read) == people)
            {
                everyoneRead.SetResult();
            }

            await everyoneRead.Task.WaitAsync(cancellationToken);
            return decisions;
        }

        public Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, CancellationToken cancellationToken) => journal.RecordAsync(id, decision, cancellationToken);

        public Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, Func<PartnerDecisions, bool> admitted, CancellationToken cancellationToken) =>
            journal.RecordAsync(id, decision, admitted, cancellationToken);

        public Task RecordAsync(PartnerDecisionId id, PartnerMaskDecision decision, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref recorded);
            return journal.RecordAsync(id, decision, cancellationToken);
        }
    }
}
