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
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;

// Bindings of partner-companies.feature: the declaration of a partner company and the entry of its people (FR-603, NFR-07),
// at the use-case level. The companies are kept by the real file adapter, in a temporary directory, beside those the
// settings seed; the rights of each person and the issuers reserved are read by the real adapters of UserAuthorizationModule,
// from the claims their token would carry. The refusals and the lines are written with the product's French labels
// (MessageBundle); the dates are read in UTC. The sign-in itself, against Keycloak, is Foundry.IntegrationTest.
namespace Foundry.UnitTest.DeclaredPartners;

[Binding]
[Scope(Tag = "partner-companies")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PartnerCompaniesSteps : IDisposable
{
    private const string LumenIssuer = "https://login.lumenbank.example";
    private const string Marc = "marc.roy@lumenbank.example";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-partner-companies-").FullName;
    private readonly Dictionary<string, string?> settings = [];
    private readonly PassTime clock = new();
    private readonly FileCatalogueStore catalogue;
    private readonly FilePartnerDecisionJournal openings;
    private readonly FilePartnerCatalogueStore views;
    private readonly List<string> answers = [];
    private ClaimsPrincipal nadia = Person("Nadia", null, "foundry-admins");
    private ClaimsPrincipal visitor = new();
    private string? refusal;

    public PartnerCompaniesSteps()
    {
        catalogue = new FileCatalogueStore(directory);
        openings = new FilePartnerDecisionJournal(directory);
        views = new FilePartnerCatalogueStore(directory);
        clock.Now = At("2027-01-06");
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^l'émetteur interne (\S+)$")]
    public void TheInternalIssuer(string issuer) => settings["FOUNDRY_OIDC_AUTH_SERVER_URL"] = issuer;

    [Given(@"^Nadia, administratrice de l'instance$")]
    public void NadiaAdministersTheInstance() => Rights(nadia).RequireAdministrator();

    [Given(@"^l'identité de Nadia émise par (\S+), le nom que se donne l'émetteur interne$")]
    public void TheIdentityOfNadiaIsIssuedBy(string issuer) => nadia = Person("Nadia", issuer, "foundry-admins");

    [Given(@"^« (.+) » déclarée par Nadia avec l'émetteur (\S+) et l'administrateur (\S+)$")]
    public async Task Declared(string name, string issuer, string administrator) => await DeclareAsync(nadia, name, issuer, administrator);

    [Given(@"^« (.+) » déjà déclarée par Nadia avec l'émetteur (\S+)$")]
    public async Task AlreadyDeclared(string name, string issuer) => await DeclareAsync(nadia, name, issuer, Marc);

    [Given(@"^« (.+) » amorcée par réglages avec l'émetteur (\S+)$")]
    public void Seeded(string name, string issuer)
    {
        var slug = PartnerCompany.Named(name).Id.Value;
        settings["foundry:partners"] = slug;
        settings[$"foundry:partner:{slug}:name"] = name;
        settings[$"foundry:partner:{slug}:issuer"] = issuer;
    }

    [Given(@"^l'adresse du portail de « (\S+) » propose à une personne non connectée « (.+) »$")]
    public async Task TheAddressOffersToSignIn(string company, string offer)
    {
        var portal = await new ReadPartnerSignInUseCase(Companies()).HandleAsync(new ReadPartnerSignInQuery(company), Token);
        Assert.Equal((company, offer), (portal.Company, French.Text("ui.partnerPortal.signIn", portal.Name)));
    }

    [When(@"^Nadia déclare le (\S+) « (.+) » avec l'émetteur (\S+) et l'administrateur (\S+)$")]
    public async Task NadiaDeclares(string day, string name, string issuer, string administrator)
    {
        clock.Now = At(day);
        await TryAsync(() => DeclareAsync(nadia, name, issuer, administrator));
    }

    [When(@"^Inès, membre de (\S+), déclare « (.+) » avec l'émetteur (\S+) et l'administrateur (\S+)$")]
    public async Task InesDeclares(string team, string name, string issuer, string administrator) =>
        await TryAsync(() => DeclareAsync(Person("Inès", null, team), name, issuer, administrator));

    [When(@"^Marc, administrateur de Lumen Bank, dont le compte porte aussi les groupes (\S+) et (\S+), tente de déclarer « (.+) »$")]
    public async Task MarcDeclares(string administrators, string team, string name)
    {
        visitor = Partner(Marc, LumenIssuer, null, administrators, team);
        await TryAsync(() => DeclareAsync(visitor, name, "https://sso.orion.example", "eva@orion.example"));
    }

    [When(@"^(\S+@\S+), authentifiée? chez (\S+), ouvre l'adresse du portail de « (\S+) »$")]
    public async Task OpensTheAddress(string email, string issuer, string company) => await OpenAsync(Partner(email, issuer, null), company);

    [When(@"^(\S+@\S+), dont l'adresse est (vérifiée|non vérifiée), authentifié chez (\S+), ouvre l'adresse du portail de « (\S+) »$")]
    public async Task OpensTheAddress(string email, string verification, string issuer, string company) =>
        await OpenAsync(Partner(email, issuer, verification == "vérifiée"), company);

    [Given(@"^le catalogue garde (\S+) et (\S+) de (\S+)$")]
    public async Task TheCatalogueKeeps(string first, string second, string team) =>
        await catalogue.WriteAsync(InternalCatalogue.Of([Entry(first, team), Entry(second, team)], clock.Now), Token);

    [When(@"^une passe des vues des partenaires est faite$")]
    public async Task APassIsMade() =>
        await new ProjectPartnerCataloguesUseCase(catalogue, PartnerContentOf.Nothing, openings, Companies(), views).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token);

    [When(@"^Inès, de (\S+), ouvre (\S+) à Lumen Bank et une passe des vues des partenaires est faite$")]
    public async Task InesOpens(string team, string api)
    {
        var move = new PartnerMove(new PartnerOpening(new ApiName(api), new PartnerCompanyId("lumen-bank")), PartnerDecisionKind.Opening);
        await new DecidePartnerOpeningUseCase(catalogue, Companies(), openings, clock, SignedInUser.ManagerOf(team))
            .HandleAsync(new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), move, new PartnerDecider("Inès")), Token);
        await APassIsMade();
    }

    [Then(@"^(.+) apparaît dans la liste des entreprises partenaires avec l'émetteur (\S+) et l'administrateur (\S+)$")]
    public async Task IsListed(string name, string issuer, string administrator)
    {
        var line = await LineAsync(name);
        Assert.Equal((issuer, administrator), (line.Issuer, line.Administrator));
    }

    [Then(@"^la ligne de (.+) affiche « (.+) »$")]
    public async Task TheLineShows(string name, string text)
    {
        var line = await LineAsync(name);
        Assert.Equal(text, line.DeclaredAt is { } at
            ? French.Text("ui.admin.partners.declared", line.DeclaredBy!, at.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
            : French.Text("ui.admin.partners.seeded"));
    }

    [Then(@"^(.+) n'apparaît pas dans la liste des entreprises partenaires$")]
    public async Task IsNotListed(string name) => Assert.DoesNotContain(await ListedAsync(nadia), company => company.Name == name);

    [Then(@"^la liste des entreprises partenaires est vide$")]
    public async Task TheListIsEmpty() => Assert.Empty(await ListedAsync(nadia));

    [Then(@"^la liste des entreprises partenaires est « (.+) »$")]
    public async Task TheListIs(string names) => Assert.Equal(names, string.Join(", ", (await ListedAsync(nadia)).Select(company => company.Name)));

    [Then(@"^la liste des entreprises partenaires garde (.+) avec l'émetteur (\S+)$")]
    public async Task TheListKeeps(string name, string issuer)
    {
        var kept = Assert.Single(await ListedAsync(nadia));
        Assert.Equal((name, issuer), (kept.Name, kept.Issuer));
    }

    [Then(@"^Inès ne lit pas la liste des entreprises partenaires$")]
    public async Task InesDoesNotReadTheList() =>
        await Assert.ThrowsAsync<NotAnAdministratorException>(() => ListedAsync(Person("Inès", null, "payments-team")));

    [Then(@"^la déclaration est refusée avec « (.+) »$")]
    public void TheDeclarationIsRefusedWith(string text) => Assert.Equal(text, refusal);

    [Then(@"^il arrive sur le portail de (.+)$")]
    public void ArrivesOnThePortalOf(string name) => Assert.Equal([name], answers);

    [Then(@"^il voit « (.+) »$")]
    public void Sees(string page) => Assert.Equal([page], answers);

    [Then(@"^le portail de (.+) affiche « (.+) »$")]
    public async Task ThePortalShows(string name, string role)
    {
        var portal = await new ReadPartnerCatalogueUseCase(views, Companies(), Rights(visitor)).HandleAsync(new ReadPartnerCatalogueQuery(), Token);
        Assert.Equal((name, true), (portal.Name, portal.Administrator));
        Assert.Equal(role, French.Text("ui.partnerPortal.role.administrator"));
    }

    [Then(@"^les deux adresses répondent la même page « (.+) », sans aucun nom$")]
    public void BothAnswerTheSamePage(string page) => Assert.Equal([page, page], answers);

    [Then(@"^l'adresse du portail de « (.+) » répond « (.+) » à une personne non connectée$")]
    public async Task TheAddressAnswersSignedOut(string company, string page)
    {
        var refused = await Assert.ThrowsAsync<PartnerPageNotFoundException>(() => new ReadPartnerSignInUseCase(Companies()).HandleAsync(new ReadPartnerSignInQuery(company), Token));
        Assert.Equal(page, French.Text(refused.Message));
    }

    [Then(@"^Marc n'appartient à aucune équipe interne$")]
    public void MarcBelongsToNoTeam()
    {
        Assert.Empty(Rights(visitor).TeamSpaces());
        Assert.Throws<NotAnInternalUserException>(Rights(visitor).RequireInternalUser);
    }

    [Then(@"^Marc ne voit aucune API au portail de Lumen Bank$")]
    public async Task MarcSeesNoApi() => Assert.Empty(await ApisOfMarcAsync());

    [Then(@"^Marc voit au portail de Lumen Bank le seul (\S+)$")]
    public async Task MarcSeesOnly(string api) => Assert.Equal([api], await ApisOfMarcAsync());

    private async Task DeclareAsync(ClaimsPrincipal person, string name, string issuer, string administrator)
    {
        var company = new FederatedCompany(PartnerCompany.Named(name), new PartnerFederation(PartnerIssuer.Of(issuer), PartnerAdministrator.Of(administrator)));
        var rights = Services(person);
        await new DeclarePartnerCompanyUseCase(rights.GetRequiredService<IUserAuthorization>(), rights.GetRequiredService<IPartnerIssuerSettings>(), Companies(), clock)
            .HandleAsync(new DeclarePartnerCompanyCommand(new PartnerDeclarationId(Guid.NewGuid()), company, new PartnerDecider(person.Identity!.Name!)), Token);
    }

    private async Task TryAsync(Func<Task> declare)
    {
        try
        {
            await declare();
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused switch
            {
                PartnerIssuerTakenException taken => French.Text(taken.Message, taken.Company),
                PartnerCompanyAlreadyDeclaredException known => French.Text(known.Message, known.Company),
                _ => French.Text(refused.Message),
            };
        }
    }

    private async Task OpenAsync(ClaimsPrincipal person, string company)
    {
        visitor = person;
        try
        {
            answers.Add((await new ReadPartnerPortalUseCase(Companies(), Rights(person)).HandleAsync(new ReadPartnerPortalQuery(company), Token)).Name);
        }
        catch (PartnerPageNotFoundException missing)
        {
            answers.Add(French.Text(missing.Message));
        }
    }

    private async Task<PartnerCompanyViewModel> LineAsync(string name) => Assert.Single(await ListedAsync(nadia), company => company.Name == name);

    private async Task<IReadOnlyList<PartnerCompanyViewModel>> ListedAsync(ClaimsPrincipal person) =>
        (await new ListPartnerCompaniesUseCase(Rights(person), Companies(), catalogue, openings).HandleAsync(new ListPartnerCompaniesQuery(), Token)).Companies;

    private async Task<IEnumerable<string>> ApisOfMarcAsync() =>
        (await new ReadPartnerCatalogueUseCase(views, Companies(), Rights(Partner(Marc, LumenIssuer, null))).HandleAsync(new ReadPartnerCatalogueQuery(), Token)).Apis.Select(api => api.Name);

    /// <summary>The companies the settings seed and those declared, read anew: no memory between two steps.</summary>
    private KnownPartnerCompanies Companies() => new(SeededPartners.Of(Configuration()), new FilePartnerCompanyJournal(directory), clock);

    private IUserAuthorization Rights(ClaimsPrincipal person) => Services(person).GetRequiredService<IUserAuthorization>();

    private ServiceProvider Services(ClaimsPrincipal person)
    {
        var known = Companies().ReadAsync(Token).GetAwaiter().GetResult();
        return new ServiceCollection().AddUserAuthorizationModule(Configuration(), _ => person, _ => known, _ => Domain.Access.InstanceRights.Undecided).BuildServiceProvider();
    }

    private IConfiguration Configuration() => new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

    /// <summary>A person of the company itself, their identity naming its issuer or not.</summary>
    private static ClaimsPrincipal Person(string name, string? issuer, string group) => new(new ClaimsIdentity(
        [new Claim("preferred_username", name), new Claim("groups", group), .. issuer is null ? Array.Empty<Claim>() : [new Claim("iss", issuer)]],
        "Bearer", "preferred_username", "groups"));

    /// <summary>A person this issuer signed in, with their e-mail address, whether it says it verified it, and these groups.</summary>
    private static ClaimsPrincipal Partner(string email, string issuer, bool? verified, params string[] groups) => new(new ClaimsIdentity(
        [
            new Claim("preferred_username", email), new Claim("iss", issuer), new Claim("email", email),
            .. verified is { } said ? new[] { new Claim("email_verified", said ? "true" : "false") } : [],
            .. groups.Select(group => new Claim("groups", group)),
        ], "Bearer", "preferred_username", "groups"));

    private static CatalogueEntry Entry(string name, string team) =>
        new(new ServedApi(ApiIdentity.Of(name, "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(null)));

    private static DateTimeOffset At(string day) => DateTimeOffset.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
