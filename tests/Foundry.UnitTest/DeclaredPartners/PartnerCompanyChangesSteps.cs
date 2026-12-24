using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Claims;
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
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;

// Bindings of partner-company-changes.feature: a partner company changed or withdrawn, and the entry of its people after it
// (FR-603, NFR-07), at the use-case level. The companies, the openings and the views are kept by the real file adapters, in a
// temporary directory, and read anew at each step; the rights of each person are read by the real adapter, from the claims their
// token would carry. The lines and the refusals are written with the product's French labels (MessageBundle), as the pages
// compose them; the dates are read in UTC. The sessions and the tokens cut, on two replicas, are Foundry.IntegrationTest.
namespace Foundry.UnitTest.DeclaredPartners;

[Binding]
[Scope(Tag = "partner-company-changes")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PartnerCompanyChangesSteps : IDisposable
{
    private const string LumenIssuer = "https://login.lumenbank.example";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly ClaimsPrincipal Nadia = Person("Nadia", "foundry-admins");
    private static readonly ClaimsPrincipal Ines = Person("Inès", "payments-team");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-partner-changes-").FullName;
    private readonly Dictionary<string, string?> settings = [];
    private readonly PassTime clock = new();
    private readonly FileCatalogueStore catalogue;
    private readonly FilePartnerDecisionJournal openings;
    private readonly FilePartnerCatalogueStore views;
    private PartnerCompanyViewModel? form;
    private PartnerCompanyId? former;
    private string? refusal;
    private string? unreadable;

    public PartnerCompanyChangesSteps()
    {
        catalogue = new FileCatalogueStore(directory);
        openings = new FilePartnerDecisionJournal(directory);
        views = new FilePartnerCatalogueStore(directory);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^l'émetteur interne (\S+)$")]
    public void TheInternalIssuer(string issuer) => settings["FOUNDRY_OIDC_AUTH_SERVER_URL"] = issuer;

    [Given(@"^« (.+) » amorcée par réglages avec l'émetteur (\S+)$")]
    [When(@"^les réglages amorcent « (.+) » avec l'émetteur (\S+)$")]
    public void Seeded(string name, string issuer)
    {
        var slug = PartnerCompany.Named(name).Id.Value;
        settings["foundry:partners"] = settings.TryGetValue("foundry:partners", out var others) ? others + "," + slug : slug;
        settings[$"foundry:partner:{slug}:name"] = name;
        settings[$"foundry:partner:{slug}:issuer"] = issuer;
    }

    [Given(@"^« (.+) » déclarée par Nadia le (\S+) avec l'émetteur (\S+) et l'administrateur (\S+)$")]
    public async Task Declared(string name, string day, string issuer, string administrator) => await DeclareAsync(day, name, issuer, administrator);

    [When(@"^Nadia déclare le (\S+) « (.+) » avec l'émetteur (\S+) et l'administrateur (\S+)$")]
    public async Task NadiaDeclares(string day, string name, string issuer, string administrator) => await TryAsync(() => DeclareAsync(day, name, issuer, administrator));

    [Given(@"^(\S+), de (\S+), ouverte à Lumen Bank par Inès le (\S+)$")]
    public async Task Opened(string api, string team, string day)
    {
        await catalogue.WriteAsync(InternalCatalogue.Of([Entry(api, team), Entry("acme-ledger", team)], At(day)), Token);
        await InesOpens(day, api);
        former = new PartnerCompanyId("lumen-bank");
    }

    [When(@"^Inès ouvre le (\S+) (\S+) à Lumen Bank$")]
    public async Task InesOpens(string day, string api)
    {
        clock.Now = At(day);
        await OpenAsync(api, "lumen-bank");
        await PassAsync();
    }

    [When(@"^Nadia change le (\S+) (l'administrateur|l'émetteur|le nom|l'adresse du portail) de (.+?) en (« .+ »|\S+)$")]
    [Given(@"^Nadia a changé le (\S+) (l'administrateur|l'émetteur|le nom|l'adresse du portail) de (.+?) en (« .+ »|\S+)$")]
    public async Task NadiaChanges(string day, string what, string name, string value)
    {
        clock.Now = At(day);
        var read = await RowAsync(name);
        await TryAsync(() => ChangeAsync(Nadia, read, With(read, what, value.Trim('«', '»', ' '))));
    }

    [When(@"^Inès change l'administrateur de Lumen Bank en (\S+)$")]
    public async Task InesChanges(string administrator)
    {
        var read = await RowAsync("Lumen Bank");
        await TryAsync(() => ChangeAsync(Ines, read, read with { Administrator = administrator }));
    }

    [When(@"^Nadia retire le (\S+) (.+)$")]
    [Given(@"^Nadia a retiré le (\S+) (.+)$")]
    public async Task NadiaWithdraws(string day, string name)
    {
        clock.Now = At(day);
        var read = await RowAsync(name);
        await TryAsync(() => WithdrawAsync(Nadia, read));
        await PassAsync();
    }

    [When(@"^Inès retire Lumen Bank$")]
    public async Task InesWithdraws()
    {
        var read = await RowAsync("Lumen Bank");
        await TryAsync(() => WithdrawAsync(Ines, read));
    }

    [Given(@"^Nadia a ouvert la fiche de (.+)$")]
    public async Task NadiaReadsTheForm(string name) => form = await RowAsync(name);

    [Given(@"^Paul, autre administrateur, change entre-temps l'émetteur de (.+) en (\S+)$")]
    public async Task PaulChanges(string name, string issuer)
    {
        var read = await RowAsync(name);
        await ChangeAsync(Person("Paul", "foundry-admins"), read, read with { Issuer = issuer });
    }

    [When(@"^Nadia enregistre sa fiche avec l'administrateur (\S+)$")]
    public async Task NadiaSavesHerForm(string administrator) => await TryAsync(() => ChangeAsync(Nadia, form!, form! with { Administrator = administrator }));

    [When(@"^Nadia confirme le retrait depuis sa fiche$")]
    public async Task NadiaConfirmsTheWithdrawal() => await TryAsync(() => WithdrawAsync(Nadia, form!));

    [Then(@"^la demande est refusée avec « (.+) »$")]
    public void TheRequestIsRefusedWith(string text)
    {
        Assert.Equal(text, refusal);
        refusal = null;
    }

    [Then(@"^la ligne de (.+) affiche l'administrateur (\S+) et « (.+) »$")]
    public async Task TheRowShows(string name, string administrator, string text)
    {
        var row = await RowAsync(name);
        Assert.Equal((administrator, text), (row.Administrator, French.Text("ui.admin.partners.changed", row.ChangedBy!, DayOf(row.ChangedAt!.Value))));
    }

    [Then(@"^la ligne de (.+) garde l'émetteur (\S+)$")]
    public async Task TheRowKeepsTheIssuer(string name, string issuer) => Assert.Equal(issuer, (await RowAsync(name)).Issuer);

    [Given(@"^(les API du catalogue|les choix d'ouverture) ne peuvent pas être lus$")]
    public void CannotBeRead(string source) => unreadable = source;

    [Then(@"^la ligne de (.+) ne dit pas combien d'API elle perd$")]
    public async Task TheRowDoesNotTellTheLoss(string name) => Assert.Null((await RowAsync(name)).OpenApis);

    [Given(@"^la ligne de (.+) annonce (\d+) API perdue au retrait$")]
    public async Task TheRowTellsTheLoss(string name, int apis) => Assert.Equal(apis, (await RowAsync(name)).OpenApis);

    [Then(@"^la liste des entreprises partenaires est « (.+) »$")]
    public async Task TheListIs(string names) => Assert.Equal(names, string.Join(", ", (await ListedAsync()).Companies.Select(company => company.Name)));

    [Then(@"^le journal des entreprises partenaires a (\d+) ligne$")]
    public async Task TheJournalHas(int lines) => Assert.Equal(lines, (await JournalAsync()).Count);

    [Then(@"^le journal des entreprises partenaires affiche, de la plus récente à la plus ancienne$")]
    public async Task TheJournalShows(DataTable lines) => Assert.Equal(lines.Rows.Select(row => row["ligne"]), await JournalAsync());

    [Then(@"^la première ligne du journal est « (.+) »$")]
    public async Task TheFirstLineIs(string line) => Assert.Equal(line, (await JournalAsync())[0]);

    [Then(@"^(\S+@\S+), authentifiée? chez (\S+), arrive au portail « (\S+) » avec « (.+) »$")]
    public async Task ArrivesAdministrator(string email, string issuer, string address, string role)
    {
        var person = Partner(email, issuer);
        Assert.StartsWith("Lumen Bank", await AnswerAsync(address, person), StringComparison.Ordinal);
        Assert.Equal((true, role), ((await PortalAsync(person)).Administrator, French.Text("ui.partnerPortal.role.administrator")));
    }

    [Then(@"^(\S+@\S+), authentifié chez (\S+) avec le groupe « (\S+) », arrive au portail « (\S+) » sans « rôle : administrateur »$")]
    public async Task ArrivesMember(string email, string issuer, string group, string address)
    {
        var person = Partner(email, issuer, group);
        Assert.Equal("Lumen Bank", await AnswerAsync(address, person));
        Assert.False((await PortalAsync(person)).Administrator);
    }

    [Then(@"^(\S+@\S+), authentifié chez (\S+), voit au portail « (\S+) » la page « (.+) »$")]
    public async Task SeesThePage(string email, string issuer, string address, string page) => Assert.Equal(page, await AnswerAsync(address, Partner(email, issuer)));

    [Then(@"^(\S+@\S+) voit au portail de (.+) le seul (\S+)$")]
    public async Task SeesOnly(string email, string name, string api)
    {
        await PassAsync();
        var portal = await PortalAsync(Partner(email, LumenIssuer));
        Assert.Equal((name, api), (portal.Name, Assert.Single(portal.Apis).Name));
    }

    [Then(@"^(\S+@\S+) ne voit aucune API au portail de Lumen Bank$")]
    public async Task SeesNoApi(string email) => Assert.Empty((await PortalAsync(Partner(email, LumenIssuer))).Apis);

    [Then(@"^une passe des vues des partenaires n'y change rien$")]
    public async Task APassChangesNothing()
    {
        await PassAsync();
        Assert.Empty((await PortalAsync(Partner("marc.roy@lumenbank.example", LumenIssuer))).Apis);
    }

    [Then(@"^une identité marquée du partenariat d'avant le retrait n'a plus d'entreprise$")]
    public void AnIdentityOfBeforeHasNoCompany()
    {
        var marc = Partner("marc.roy@lumenbank.example", LumenIssuer, "partner:lumen-bank");
        UserAuthorizationModule.MarkPartner(marc, former);
        Assert.Null(Rights(marc).PartnerCompany());
        Assert.False(Rights(marc).AdministersPartnerCompany());
        Assert.Throws<NotAnInternalUserException>(Rights(marc).RequireInternalUser);
    }

    [Then(@"^l'adresse « (\S+) » répond comme l'adresse « (\S+) » à une personne non connectée et à (\S+) de (\S+)$")]
    public async Task TheAddressAnswersAsAnother(string address, string nowhere, string email, string issuer)
    {
        foreach (var person in new[] { null, Partner(email, issuer) })
        {
            Assert.Equal(("Page introuvable", "Page introuvable"), (await AnswerAsync(address, person), await AnswerAsync(nowhere, person)));
        }
    }

    [Then(@"^l'adresse « (\S+) » propose « (.+) »$")]
    public async Task TheAddressOffers(string address, string offer) => Assert.Equal((offer, address), await OfferAsync(address));

    [Then(@"^l'adresse « (\S+) » mène à l'adresse « (\S+) »$")]
    public async Task TheAddressLeadsTo(string former, string address) => Assert.Equal(address, (await OfferAsync(former)).Address);

    [Then(@"^Inès ne peut plus ouvrir (\S+) à « (\S+) », refusée avec « (.+) »$")]
    public async Task InesMayNotOpen(string api, string company, string text)
    {
        await TryAsync(() => OpenAsync(api, company));
        TheRequestIsRefusedWith(text);
    }

    [Then(@"^le journal de (\S+) affiche « (.+) »$")]
    public async Task TheJournalOfTheTeamShows(string team, string line)
    {
        var journal = await new ListTeamPartnerDecisionsUseCase(catalogue, Companies(), openings, new NoRecettes(), Rights(Ines))
            .HandleAsync(new ListTeamPartnerDecisionsQuery(new TeamSpaceId(team)), Token);
        var decision = Assert.Single(journal.Decisions);
        Assert.Equal(line, French.Text("ui.partners.decision", decision.By, DayOf(decision.At), decision.CompanyName, French.Text("ui.partners.decision.opening")));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task DeclareAsync(string day, string name, string issuer, string administrator)
    {
        clock.Now = At(day);
        var company = new FederatedCompany(PartnerCompany.Named(name), new PartnerFederation(PartnerIssuer.Of(issuer), PartnerAdministrator.Of(administrator)));
        await new DeclarePartnerCompanyUseCase(Rights(Nadia), Issuers(Nadia), Companies(), clock).HandleAsync(new DeclarePartnerCompanyCommand(NewId(), company, new PartnerDecider("Nadia")), Token);
    }

    private async Task ChangeAsync(ClaimsPrincipal person, PartnerCompanyViewModel read, PartnerCompanyViewModel to) =>
        await new ChangePartnerCompanyUseCase(Rights(person), Issuers(person), Companies(), clock).HandleAsync(
            new ChangePartnerCompanyCommand(NewId(), new PartnerCompanyRead(read.Company, read.Revision),
                new PartnerCompanyForm(to.Name, PortalAddress.Of(to.Address), new PartnerFederation(PartnerIssuer.Of(to.Issuer), PartnerAdministrator.Of(to.Administrator))),
                new PartnerDecider(person.Identity!.Name!)), Token);

    private async Task WithdrawAsync(ClaimsPrincipal person, PartnerCompanyViewModel read) =>
        await new WithdrawPartnerCompanyUseCase(Rights(person), Companies(), clock).HandleAsync(
            new WithdrawPartnerCompanyCommand(NewId(), new PartnerCompanyRead(read.Company, read.Revision), new PartnerDecider(person.Identity!.Name!)), Token);

    private async Task OpenAsync(string api, string company) =>
        await new DecidePartnerOpeningUseCase(catalogue, Companies(), openings, clock, SignedInUser.ManagerOf("payments-team")).HandleAsync(
            new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()),
                new PartnerMove(new PartnerOpening(new ApiName(api), new PartnerCompanyId(company)), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Token);

    private async Task PassAsync() =>
        await new ProjectPartnerCataloguesUseCase(catalogue, PartnerContentOf.Nothing, openings, Companies(), views).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token);

    private static PartnerCompanyViewModel With(PartnerCompanyViewModel read, string what, string value) => what switch
    {
        "l'administrateur" => read with { Administrator = value },
        "l'émetteur" => read with { Issuer = value },
        "le nom" => read with { Name = value },
        _ => read with { Address = value },
    };

    private async Task TryAsync(Func<Task> decide)
    {
        try
        {
            await decide();
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused switch
            {
                PartnerIssuerTakenException taken => French.Text(taken.Message, taken.Company),
                PartnerCompanyAlreadyDeclaredException known => French.Text(known.Message, known.Company),
                PartnerPortalAddressTakenException taken => French.Text(taken.Message, taken.Company),
                PartnerCompanySeededException seeded => French.Text(seeded.Message, seeded.Company),
                PartnerCompanyChangedException changed => French.Text(changed.Message, changed.Company),
                PartnerCompanyUnknownException unknown => French.Text(unknown.Message, unknown.Company),
                _ => French.Text(refused.Message),
            };
        }
    }

    private async Task<PartnerCompaniesViewModel> ListedAsync() =>
        await new ListPartnerCompaniesUseCase(Rights(Nadia), Companies(),
            unreadable == "les API du catalogue" ? new Unreadable() : catalogue, unreadable == "les choix d'ouverture" ? new Unreadable() : openings).HandleAsync(new ListPartnerCompaniesQuery(), Token);

    private async Task<PartnerCompanyViewModel> RowAsync(string name) => Assert.Single((await ListedAsync()).Companies, company => company.Name == name);

    /// <summary>The journal as the Administration writes it: a change of the name or of the address alone does not repeat the company.</summary>
    private async Task<List<string>> JournalAsync() => [.. (await ListedAsync()).Decisions.Select(LineOf)];

    private static string LineOf(PartnerCompanyDecisionViewModel decision)
    {
        var changes = decision.Changes.Select(change => French.Text("ui.admin.partners.journal.change",
            French.Text("ui.admin.partners.journal." + change.Subject), change.From!, change.To!)).ToList();
        string[] about = decision.Kind == "change" && decision.Changes.All(change => change.Subject is "name" or "address") ? [] : [decision.Company];
        string[] kind = decision.Kind == "change" ? [] : [French.Text("ui.admin.partners.journal." + decision.Kind)];
        return French.Text("ui.admin.partners.journal.line", decision.By, DayOf(decision.At), string.Join(" · ", [.. about, .. changes, .. kind]));
    }

    private async Task<string> AnswerAsync(string address, ClaimsPrincipal? person)
    {
        try
        {
            return person is null
                ? (await new ReadPartnerSignInUseCase(Companies()).HandleAsync(new ReadPartnerSignInQuery(address), Token)).Name
                : (await new ReadPartnerPortalUseCase(Companies(), Rights(person)).HandleAsync(new ReadPartnerPortalQuery(address), Token)).Name;
        }
        catch (PartnerPageNotFoundException missing)
        {
            return French.Text(missing.Message);
        }
    }

    private async Task<(string Offer, string Address)> OfferAsync(string address)
    {
        var portal = await new ReadPartnerSignInUseCase(Companies()).HandleAsync(new ReadPartnerSignInQuery(address), Token);
        return (French.Text("ui.partnerPortal.signIn", portal.Name), portal.Address);
    }

    private async Task<PartnerCatalogueViewModel> PortalAsync(ClaimsPrincipal person) =>
        await new ReadPartnerCatalogueUseCase(views, Companies(), Rights(person)).HandleAsync(new ReadPartnerCatalogueQuery(), Token);

    /// <summary>The companies the settings seed and those declared, read anew: no memory between two steps.</summary>
    private KnownPartnerCompanies Companies() => new(SeededPartners.Of(Configuration()), new FilePartnerCompanyJournal(directory), clock);

    private IUserAuthorization Rights(ClaimsPrincipal person) => Services(person).GetRequiredService<IUserAuthorization>();

    private IPartnerIssuerSettings Issuers(ClaimsPrincipal person) => Services(person).GetRequiredService<IPartnerIssuerSettings>();

    private ServiceProvider Services(ClaimsPrincipal person)
    {
        var known = Companies().ReadAsync(Token).GetAwaiter().GetResult();
        return new ServiceCollection().AddUserAuthorizationModule(Configuration(), _ => person, _ => known, _ => Domain.Access.InstanceRights.Undecided).BuildServiceProvider();
    }

    private IConfiguration Configuration() => new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

    private static PartnerDeclarationId NewId() => new(Guid.NewGuid());

    private static ClaimsPrincipal Person(string name, string group) =>
        new(new ClaimsIdentity([new Claim("preferred_username", name), new Claim("groups", group)], "Bearer", "preferred_username", "groups"));

    private static ClaimsPrincipal Partner(string email, string issuer, params string[] groups) => new(new ClaimsIdentity(
        [new Claim("preferred_username", email), new Claim("iss", issuer), new Claim("email", email), .. groups.Select(group => new Claim("groups", group))],
        "Bearer", "preferred_username", "groups"));

    private static CatalogueEntry Entry(string name, string team) =>
        new(new ServedApi(ApiIdentity.Of(name, "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(null)));

    private static string DayOf(DateTimeOffset at) => at.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateTimeOffset At(string day) => DateTimeOffset.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>What decides how many APIs a company sees, when its storage cannot be read.</summary>
    private sealed class Unreadable : IKeptCatalogueGateway, IKeptPartnerDecisionsGateway
    {
        Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken) => throw new IOException("The catalogue is gone");

        Task<PartnerDecisions> IKeptPartnerDecisionsGateway.ReadAsync(CancellationToken cancellationToken) => throw new IOException("The openings are gone");

        Task<PartnerMaskDecisions> IKeptPartnerDecisionsGateway.ReadMasksAsync(CancellationToken cancellationToken) => throw new IOException("The masks are gone");
    }
}
