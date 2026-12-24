using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerOpenings;
using Foundry.UnitTest.Recette;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;

// Bindings of partner-company-export.feature: a partner company exported to a file, imported from it, and its openings confirmed
// by each owner team (FR-601, FR-603, NFR-07), at the use-case level. The companies, the decisions of the teams and the views are
// kept by the real file adapters, in a temporary directory, the file is written and read by the real adapter, and altered as
// text; the catalogue is in memory. What a page says is written with the product's French labels, as the pages compose them.
namespace Foundry.UnitTest.DeclaredPartners;

[Binding]
[Scope(Tag = "partner-company-export")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PartnerCompanyExportSteps : IDisposable
{
    private const string LumenIssuer = "https://login.lumenbank.example";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-partner-export-").FullName;
    private readonly Dictionary<string, string?> settings = [];
    private readonly PassTime clock = new();
    private readonly KeptApis catalogue = new();
    private readonly PartnerCompanyFiles files = new();
    private readonly FilePartnerDecisionJournal openings;
    private readonly FilePartnerCatalogueStore views;
    private byte[] file = [];
    private PartnerCompanyImportViewModel? imported;
    private string? refusal;

    public PartnerCompanyExportSteps()
    {
        openings = new FilePartnerDecisionJournal(directory);
        views = new FilePartnerCatalogueStore(directory);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^l'émetteur interne (\S+)$")]
    public void TheInternalIssuer(string issuer) => settings["FOUNDRY_OIDC_AUTH_SERVER_URL"] = issuer;

    [Given(@"^« Norda Bank » amorcée par réglages avec l'émetteur (\S+)$")]
    public void Seeded(string issuer)
    {
        settings["foundry:partners"] = "norda-bank";
        settings["foundry:partner:norda-bank:name"] = "Norda Bank";
        settings["foundry:partner:norda-bank:issuer"] = issuer;
    }

    [Given(@"^« (.+) » déclarée par Nadia le (\S+) avec l'émetteur (\S+) et l'administrateur (\S+)$")]
    public async Task Declared(string name, string day, string issuer, string administrator)
    {
        clock.Now = At(day);
        var company = new FederatedCompany(PartnerCompany.Named(name), new PartnerFederation(PartnerIssuer.Of(issuer), PartnerAdministrator.Of(administrator)));
        await new DeclarePartnerCompanyUseCase(Rights("Nadia"), Issuers(), Companies(), clock).HandleAsync(new DeclarePartnerCompanyCommand(NewId(), company, new PartnerDecider("Nadia")), Token);
    }

    [When(@"^Nadia déclare de nouveau « Lumen Bank » le (\S+), sans fichier$")]
    public async Task DeclaredAgain(string day) => await Declared("Lumen Bank", day, LumenIssuer, "marc.roy@lumenbank.example");

    [Given(@"^(\S+), de (\S+), ouverte à Lumen Bank le ([\d-]+)$")]
    public async Task Opened(string api, string team, string day)
    {
        catalogue.Hold(new ApiName(api), team);
        await OpenAsync(api, team, day);
    }

    [Given(@"^(\S+), de (\S+), ouverte à Lumen Bank le ([\d-]+), puis devenue privée$")]
    public async Task OpenedThenPrivate(string api, string team, string day)
    {
        await Opened(api, team, day);
        catalogue.MakePrivate(new ApiName(api), team);
    }

    [Given(@"^(\S+) est devenue privée$")]
    public void BecomesPrivate(string api) => catalogue.MakePrivate(new ApiName(api), api == "acme-orders" ? "orders-team" : "payments-team");

    [Given(@"^(\S+) disparaît du catalogue$")]
    [When(@"^(\S+) disparaît du catalogue$")]
    public void Disappears(string api) => catalogue.Forget(new ApiName(api));

    [When(@"^(\S+) passe à (\S+)$")]
    [When(@"^(\S+) revient au catalogue, de (\S+)$")]
    public void ChangesOwner(string api, string team) => catalogue.Hold(new ApiName(api), team);

    [Given(@"^(\S+) n'a plus d'équipe propriétaire$")]
    public void HasNoOwner(string api) => catalogue.Give(new ApiName(api), ApiOwner.Common());

    [Given(@"^le catalogue n'a pas encore été lu$")]
    public void NotReadYet()
    {
        catalogue.Forget(new ApiName("acme-payments"));
        catalogue.Forget(new ApiName("acme-orders"));
    }

    [Given(@"^Nadia a renommé Lumen Bank en « (.+) », au portail « (\S+) », le (\S+)$")]
    public async Task Renamed(string name, string address, string day)
    {
        clock.Now = At(day);
        var read = await RowAsync("Lumen Bank");
        await new ChangePartnerCompanyUseCase(Rights("Nadia"), Issuers(), Companies(), clock).HandleAsync(
            new ChangePartnerCompanyCommand(NewId(), new PartnerCompanyRead(read.Company, read.Revision),
                new PartnerCompanyForm(name, PortalAddress.Of(address), new PartnerFederation(PartnerIssuer.Of(read.Issuer), PartnerAdministrator.Of(read.Administrator))),
                new PartnerDecider("Nadia")), Token);
    }

    [When(@"^(Nadia|Inès) exporte (.+)$")]
    public async Task Exports(string person, string name) => await TryAsync(async () => file = await ExportAsync(person, PartnerCompany.Named(name).Id.Value));

    [Given(@"^Nadia a exporté (.+), puis l'a retirée le (\S+)$")]
    public async Task ExportedThenWithdrawn(string name, string day)
    {
        file = await ExportAsync("Nadia", (await RowAsync(name)).Company);
        await Withdrawn(name, day);
    }

    [Given(@"^Nadia a retiré (Lumen Bank) le (\S+)$")]
    public async Task Withdrawn(string name, string day)
    {
        clock.Now = At(day);
        var read = await RowAsync(name);
        await new WithdrawPartnerCompanyUseCase(Rights("Nadia"), Companies(), clock).HandleAsync(
            new WithdrawPartnerCompanyCommand(NewId(), new PartnerCompanyRead(read.Company, read.Revision), new PartnerDecider("Nadia")), Token);
        await PassAsync();
    }

    [Given(@"^dans le fichier, (.+)$")]
    public void Altered(string alteration)
    {
        var text = Encoding.UTF8.GetString(file);
        file = Encoding.UTF8.GetBytes(alteration switch
        {
            "la fin manque" => text[..^20],
            "il pèse plus de 256 Kio" => text + new string(' ', 256 * 1024),
            _ => Rewritten(text, alteration),
        });
    }

    [Given(@"^Nadia a importé le fichier le (\S+)$")]
    public async Task Imported(string day)
    {
        clock.Now = At(day);
        await ImportAsync("Nadia");
        await PassAsync();
    }

    [When(@"^Nadia importe le fichier le (\S+)$")]
    public async Task Imports(string day) => await TryAsync(() => Imported(day));

    [When(@"^(Inès) importe le fichier$")]
    [When(@"^(Paul), autre administrateur, importe le même fichier$")]
    public async Task SomeoneImports(string person) => await TryAsync(() => ImportAsync(person));

    [When(@"^(\S+) (confirme|écarte) (\S+) pour Lumen Bank le (\S+)$")]
    public async Task Answers(string person, string answer, string api, string day)
    {
        clock.Now = At(day);
        await TryAsync(() => AnswerAsync(person, answer, api, openings));
    }

    [When(@"^Inès (\S+) (\S+) pour Lumen Bank, pendant que Léa, qui l'a lue à confirmer, (\S+)$")]
    public async Task AnswersAtOnce(string first, string api, string second)
    {
        var late = new Overtaken(openings, () => AnswerAsync("Inès", first, api, openings));
        await TryAsync(() => AnswerAsync("Léa", second, api, late));
    }

    [When(@"^Inès ouvre (\S+) à Lumen Bank le (\S+)$")]
    public async Task InesOpens(string api, string day) => await OpenAsync(api, "payments-team", day);

    [Then(@"^le fichier contient$")]
    public void TheFileHolds(DataTable expected)
    {
        var written = files.Read(file);
        var (company, federation) = written.Company;
        var held = new Dictionary<string, string>
        {
            ["nom"] = company.Name,
            ["adresse du portail"] = company.Portal.Addresses.Current.Value,
            ["émetteur"] = federation.Issuer.Value,
            ["administrateur"] = federation.Administrator!.Email,
            ["API ouvertes"] = string.Join(", ", written.Openings.Named.Select(api => api.Value)),
            ["API comptées sans nom"] = written.Openings.Unnamed.ToString(CultureInfo.InvariantCulture),
        };
        Assert.Equal(expected.Rows.ToDictionary(row => row["champ"], row => row["valeur"]), held);
    }

    [Then(@"^le fichier nomme « (.+) » et compte (\d+) API sans la nommer$")]
    public void TheFileNamesAndCounts(string apis, int unnamed)
    {
        var written = files.Read(file).Openings;
        Assert.Equal((apis, unnamed), (string.Join(", ", written.Named.Select(api => api.Value)), written.Unnamed));
    }

    [Then(@"^le fichier ne contient ni (.+)$")]
    public void TheFileHoldsNone(string words)
    {
        var text = Encoding.UTF8.GetString(file);
        Assert.All(words.Split(", ni "), word => Assert.DoesNotContain(word.Trim('«', '»', ' '), text, StringComparison.OrdinalIgnoreCase));
    }

    [Then(@"^la ligne de (.+) affiche « (.+) »$")]
    public async Task TheRowShows(string name, string text)
    {
        var row = await RowAsync(name);
        Assert.Equal(text, French.Text("ui.admin.partners.declared", row.DeclaredBy!, DayOf(row.DeclaredAt!.Value)));
    }

    [Then(@"^la page de (\S+) affiche à (\S+) « Lumen Bank · (.+) »$")]
    public async Task ThePageShows(string api, string person, string state)
    {
        var tab = await new ReadPartnerOpeningsUseCase(catalogue, PartnerContentOf.Nothing, Companies(), openings, Rights(person)).HandleAsync(new ReadPartnerOpeningsQuery(new ApiName(api)), Token);
        var lumen = Assert.Single(tab.Companies, company => company.Name == "Lumen Bank");
        var shown = lumen switch
        {
            { Awaiting: true, Open: false } => "ui.partners.state.awaiting",
            { Open: true, Awaiting: false } => "ui.partners.state.open",
            { Open: false } => "ui.partners.state.internal",
            _ => "open and awaiting at once",
        };
        Assert.Equal(state, French.Text(shown));
    }

    [Then(@"^Nadia lit « (.+) » et « (.+) »$")]
    public void NadiaReads(string first, string second)
    {
        string[] lines =
        [
            .. imported!.Awaiting.Select(api => French.Text("ui.admin.partners.import.awaiting", api.Value)),
            .. imported.WithoutOwner.Select(api => French.Text("ui.admin.partners.import.withoutOwner", api.Value)),
            .. imported.NotFound.Select(api => French.Text("ui.admin.partners.import.notFound", api.Value)),
        ];
        Assert.Equal([first, second], lines);
    }

    [Then(@"^Nadia lit que (\d+) API n'est pas reprise, sans son nom$")]
    public void NadiaReadsHowManyAreNot(int unnamed)
    {
        Assert.Equal((unnamed, 2), (imported!.Unnamed, imported.Awaiting.Count));
        Assert.Empty(imported.NotFound);
    }

    [Then(@"^le portail de Lumen Bank ne montre aucune API$")]
    public async Task ThePortalShowsNone() => Assert.Empty((await PortalAsync()).Apis);

    [Then(@"^5 minutes après, le portail de Lumen Bank montre « (.+) »$")]
    public async Task ThePortalShows(string apis) => Assert.Equal(apis, string.Join(", ", (await PortalAsync()).Apis.Select(api => api.Name)));

    [Then(@"^ce que lit Marc de Lumen Bank est ce que lirait une entreprise à qui rien n'est proposé$")]
    public async Task NothingShows()
    {
        var portal = await PortalAsync();
        Assert.Equal(("lumen-bank", "Lumen Bank", true, 0), (portal.Company, portal.Name, portal.Administrator, portal.Apis.Count));
        // The document the partner is served, as the projection wrote it: nothing of what awaits, nor that something does.
        var kept = Assert.Single(Directory.GetFiles(Path.Combine(directory, ".catalogue", "partners"), "lumen-bank~*.json"));
        var document = JsonNode.Parse(await File.ReadAllTextAsync(kept, Token))!.AsObject();
        await Declared("Orion Credit", "2027-03-01", "https://sso.orion.example", "eva@orion.example");
        await PassAsync();
        var bare = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(directory, ".catalogue", "partners", "orion-credit.json"), Token))!.AsObject();
        document.Remove("company");
        bare.Remove("company");
        Assert.Equal(bare.ToJsonString(), document.ToJsonString());
    }

    [Then(@"^le journal de payments-team affiche en tête « (.+) »$")]
    public async Task TheTeamJournalBegins(string line)
    {
        var decision = (await TeamJournalAsync())[0];
        var kind = decision.Kind switch
        {
            PartnerDecisionKind.Opening => "opening",
            PartnerDecisionKind.Closing => "closing",
            _ => "dismissal",
        };
        Assert.Equal(line, French.Text("ui.partners.decision", decision.By, DayOf(decision.At), decision.CompanyName, French.Text("ui.partners.decision." + kind)));
    }

    [Then(@"^le journal de payments-team a (\d+) lignes$")]
    public async Task TheTeamJournalHas(int lines) => Assert.Equal(lines, (await TeamJournalAsync()).Count);

    [Then(@"^la demande est refusée avec « (.+) »$")]
    public void TheRequestIsRefusedWith(string text)
    {
        Assert.Equal(text, refusal);
        refusal = null;
    }

    [Then(@"^la liste des entreprises partenaires est « (.+) »$")]
    public async Task TheListIs(string names) => Assert.Equal(names, string.Join(", ", (await ListedAsync()).Companies.Select(company => company.Name)));

    [Then(@"^le journal des entreprises partenaires a (\d+) lignes$")]
    public async Task TheJournalHas(int lines) => Assert.Equal(lines, (await ListedAsync()).Decisions.Count);

    [Then(@"^Tom, du groupe « (\S+) » chez son fournisseur, arrive au portail « (\S+) » de (.+)$")]
    public async Task TomArrives(string group, string address, string name)
    {
        var tom = Services(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("preferred_username", "tom"), new Claim("iss", LumenIssuer), new Claim("groups", group)], "Bearer", "preferred_username", "groups")));
        var portal = await new ReadPartnerPortalUseCase(Companies(), tom.GetRequiredService<IUserAuthorization>()).HandleAsync(new ReadPartnerPortalQuery(address), Token);
        Assert.Equal(("lumen-bank", name, address), (portal.Company, portal.Name, portal.Address));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>The file, one of its values another, or a key it should not have.</summary>
    private static string Rewritten(string text, string alteration)
    {
        var document = JsonNode.Parse(text)!.AsObject();
        var company = document["company"]!.AsObject();
        var value = alteration.Split(" est ")[^1];
        switch (alteration.Split(" est ")[0])
        {
            case "la version":
                document["schemaVersion"] = int.Parse(value, CultureInfo.InvariantCulture);
                break;
            case "une clé inconnue s'ajoute":
                company["key"] = "secret";
                break;
            case var what:
                company[what switch { "l'émetteur" => "issuer", "l'adresse" => "address", "l'identifiant" => "id", "le nom" => "name", _ => "administrator" }] = value;
                break;
        }

        return document.ToJsonString();
    }

    private async Task<byte[]> ExportAsync(string person, string company)
    {
        var exported = await new ExportPartnerCompanyUseCase(Rights(person), Companies(), catalogue, openings, files).HandleAsync(new ExportPartnerCompanyQuery(company), Token);
        Assert.Equal(company, exported.Company);
        return Encoding.UTF8.GetBytes(exported.Document);
    }

    private async Task ImportAsync(string person)
    {
        var id = NewId();
        await new ImportPartnerCompanyUseCase(Rights(person), new PartnerImportSources(Issuers(), files), catalogue, Companies(), clock)
            .HandleAsync(new ImportPartnerCompanyCommand(id, file, new PartnerDecider(person)), Token);
        imported = await new ReadPartnerCompanyImportUseCase(Rights(person), files, catalogue, Companies(), openings).HandleAsync(new ReadPartnerCompanyImportQuery(id, file), Token);
    }

    private async Task OpenAsync(string api, string team, string day)
    {
        clock.Now = At(day);
        await new DecidePartnerOpeningUseCase(catalogue, Companies(), openings, clock, SignedInUser.ManagerOf(team)).HandleAsync(
            new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(Lumen(api), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Token);
    }

    private Task AnswerAsync(string person, string answer, string api, IPartnerDecisionJournalGateway journal) =>
        new AnswerPartnerProposalUseCase(catalogue, Companies(), journal, clock, Rights(person)).HandleAsync(
            new AnswerPartnerProposalCommand(new PartnerDecisionId(Guid.NewGuid()), Lumen(api), answer == "confirme", new PartnerDecider(person)), Token);

    private async Task PassAsync() =>
        await new ProjectPartnerCataloguesUseCase(catalogue, PartnerContentOf.Nothing, openings, Companies(), views).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token);

    /// <summary>What Marc, the administrator of Lumen Bank, reads of its portal once the views were written again.</summary>
    private async Task<PartnerCatalogueViewModel> PortalAsync()
    {
        await PassAsync();
        var marc = Services(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("preferred_username", "marc"), new Claim("iss", LumenIssuer), new Claim("email", "marc.roy@lumenbank.example")], "Bearer", "preferred_username", "groups")));
        return await new ReadPartnerCatalogueUseCase(views, Companies(), marc.GetRequiredService<IUserAuthorization>()).HandleAsync(new ReadPartnerCatalogueQuery(), Token);
    }

    private async Task<IReadOnlyList<TeamPartnerDecisionViewModel>> TeamJournalAsync() =>
        (await new ListTeamPartnerDecisionsUseCase(catalogue, Companies(), openings, new NoRecettes(), Rights("Inès"))
            .HandleAsync(new ListTeamPartnerDecisionsQuery(new TeamSpaceId("payments-team")), Token)).Decisions;

    private async Task TryAsync(Func<Task> decide)
    {
        try
        {
            await decide();
        }
        catch (Exception refused) when (refused is not (Xunit.Sdk.XunitException or NotImplementedException))
        {
            refusal = refused switch
            {
                PartnerIssuerTakenException taken => French.Text(taken.Message, taken.Company),
                PartnerCompanyAlreadyDeclaredException known => French.Text(known.Message, known.Company),
                PartnerPortalAddressTakenException taken => French.Text(taken.Message, taken.Company),
                PartnerCompanySeededException seeded => French.Text(seeded.Message, seeded.Company),
                PartnerCompanyUnknownException unknown => French.Text(unknown.Message, unknown.Company),
                PartnerFileVersionUnknownException later => French.Text(later.Message, later.Version),
                PartnerFileTooLargeException large => French.Text(large.Message, large.Kibibytes),
                PartnerOpeningNotAwaitedException answered => French.Text(answered.Message, answered.Api.Value, answered.Company),
                PartnerOpeningReservedToOwnerTeamException reserved => French.Text(reserved.Message, reserved.Api.Value),
                PartnersManagementMissingException missing => French.Text(missing.Message, missing.TeamSpace),
                _ => French.Text(refused.Message),
            };
        }
    }

    private async Task<PartnerCompaniesViewModel> ListedAsync() =>
        await new ListPartnerCompaniesUseCase(Rights("Nadia"), Companies(), catalogue, openings).HandleAsync(new ListPartnerCompaniesQuery(), Token);

    private async Task<PartnerCompanyViewModel> RowAsync(string name) => Assert.Single((await ListedAsync()).Companies, company => company.Name == name);

    /// <summary>The companies the settings seed and those declared, read anew: no memory between two steps.</summary>
    private KnownPartnerCompanies Companies() => new(SeededPartners.Of(Configuration()), new FilePartnerCompanyJournal(directory), clock);

    /// <summary>Nadia and Paul administer the instance, Inès and Omar the space of their team; Lucas contributes to payments-team.</summary>
    private static SignedInUser Rights(string person) => person switch
    {
        "Nadia" or "Paul" => SignedInUser.Administrator(),
        "Omar" => SignedInUser.ManagerOf("orders-team"),
        "Lucas" => SignedInUser.MemberOf("payments-team"),
        _ => SignedInUser.ManagerOf("payments-team"),
    };

    private IPartnerIssuerSettings Issuers() => Services(new ClaimsPrincipal(new ClaimsIdentity([new Claim("preferred_username", "Nadia")], "Bearer"))).GetRequiredService<IPartnerIssuerSettings>();

    private ServiceProvider Services(ClaimsPrincipal person)
    {
        var known = Companies().ReadAsync(Token).GetAwaiter().GetResult();
        return new ServiceCollection().AddUserAuthorizationModule(Configuration(), _ => person, _ => known, _ => Domain.Access.InstanceRights.Undecided).BuildServiceProvider();
    }

    private IConfiguration Configuration() => new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

    private static PartnerOpening Lumen(string api) => new(new ApiName(api), new PartnerCompanyId("lumen-bank"));

    private static PartnerDeclarationId NewId() => new(Guid.NewGuid());

    private static string DayOf(DateTimeOffset at) => at.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateTimeOffset At(string day) => DateTimeOffset.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>The journal of a person someone else decides before: after all they read, before what they decide is recorded.</summary>
    private sealed class Overtaken(IPartnerDecisionJournalGateway journal, Func<Task> before) : IPartnerDecisionJournalGateway
    {
        public Task<PartnerDecisions> ReadAsync(CancellationToken cancellationToken) => journal.ReadAsync(cancellationToken);

        public Task<PartnerMaskDecisions> ReadMasksAsync(CancellationToken cancellationToken) => journal.ReadMasksAsync(cancellationToken);

        public Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, CancellationToken cancellationToken) => journal.RecordAsync(id, decision, cancellationToken);

        public async Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, Func<PartnerDecisions, bool> admitted, CancellationToken cancellationToken)
        {
            await before();
            await journal.RecordAsync(id, decision, admitted, cancellationToken);
        }

        public Task RecordAsync(PartnerDecisionId id, PartnerMaskDecision decision, CancellationToken cancellationToken) => journal.RecordAsync(id, decision, cancellationToken);
    }
}
