using Foundry.Domain.Access;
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
using Reqnroll;

// Bindings of partner-openings.feature: the openings of an API to a named partner company and the « Portail partenaires »
// at the use-case level (EP-006-S01, FR-601, FR-603, NFR-07). The internal view a pass kept, the journal of the openings and
// the views of the partner companies are the real file adapters, in a temporary directory; the rights of each person are
// read by the real adapter of their identity (ClaimsUserAuthorization) from the claims their token would carry: Inès and
// Karim from the internal issuer, Léa from the federated issuer of Lumen Bank seeded as test data. The journal line and the
// refusals are written with the product's French labels (MessageBundle); the dates are read in UTC.
namespace Foundry.UnitTest.PartnerOpenings;

[Binding]
[Scope(Tag = "partner-openings")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PartnerOpeningsSteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";
    private const string LumenIssuer = "https://sso.lumen-bank.example/realms/lumen-bank";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");

    private readonly string directory = Path.Combine(Path.GetTempPath(), "foundry-partners-" + Guid.NewGuid().ToString("N"));
    private readonly PassTime clock = new();
    private readonly FileCatalogueStore catalogue;
    private readonly FilePartnerDecisionJournal journal;
    private readonly FilePartnerCatalogueStore views;
    private PartnersOf companies = new();
    private ClaimsPrincipal lea = Partner();
    private InstanceRoles roles = InstanceRoles.Undecided;
    private string? refusal;
    private readonly List<Exception> answers = [];

    public PartnerOpeningsSteps()
    {
        catalogue = new FileCatalogueStore(directory);
        journal = new FilePartnerDecisionJournal(directory);
        views = new FilePartnerCatalogueStore(directory);
    }

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Given(@"^Lumen Bank et sa connexion « Se connecter avec Lumen Bank » sont amorcées comme données de test par la plateforme$")]
    public void LumenBankIsSeeded() => companies = new PartnersOf(LumenBank);

    [Given(@"^une passe du catalogue faite le (\S+) à (\S+) garde (\S+) v(\S+) de (\S+) et (\S+) v(\S+) de (\S+)$")]
    public async Task APassOfTheCatalogueKeeps(string day, string time, string first, string firstVersion, string firstTeam, string second, string secondVersion, string secondTeam) =>
        await catalogue.WriteAsync(InternalCatalogue.Of([Entry(first, firstVersion, firstTeam), Entry(second, secondVersion, secondTeam)], At(day, time)), Token);

    [Given(@"^une passe des vues des partenaires faite le (\S+) à (\S+)$")]
    [When(@"^une passe des vues des partenaires faite le (\S+) à (\S+)$")]
    public async Task APassOfThePartnerViews(string day, string time)
    {
        clock.Now = At(day, time);
        await new ProjectPartnerCataloguesUseCase(catalogue, PartnerContentOf.Nothing, journal, companies, views).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token);
    }

    [Given(@"^Inès, de (\S+), a ouvert (\S+) à Lumen Bank le (\S+) à (\S+)$")]
    [When(@"^Inès, de (\S+), ouvre (\S+) à Lumen Bank le (\S+) à (\S+)$")]
    public async Task InesOpens(string team, string api, string day, string time) =>
        await DecideAsync(Internal("Inès", team), api, LumenBank.Id.Value, PartnerDecisionKind.Opening, day, time);

    [When(@"^Inès, de (\S+), referme (\S+) à Lumen Bank le (\S+) à (\S+)$")]
    public async Task InesCloses(string team, string api, string day, string time) =>
        await DecideAsync(Internal("Inès", team), api, LumenBank.Id.Value, PartnerDecisionKind.Closing, day, time);

    [When(@"^Karim, de (\S+), ouvre (\S+) à Lumen Bank le (\S+) à (\S+)$")]
    public async Task KarimOpens(string team, string api, string day, string time) =>
        await DecideAsync(Internal("Karim", team), api, LumenBank.Id.Value, PartnerDecisionKind.Opening, day, time);

    [Given(@"^Inès est Administratrice d'espace de (\S+), et Karim de (\S+)$")]
    public void TheyAdminister(string ofInes, string ofKarim) =>
        roles = InstanceRoles.Of([Naming(ofInes, Address("Inès"), SpaceRole.Administrator), Naming(ofKarim, Address("Karim"), SpaceRole.Administrator)]);

    [Given(@"^un administrateur a fait de (\S+) un (Lecteur|Contributeur) de son espace$")]
    public void TheTeamIsNamed(string team, string role) =>
        roles = InstanceRoles.Of([Naming(team, GroupName.OfTeam(new TeamSpaceId(team)), role == "Lecteur" ? SpaceRole.Reader : SpaceRole.Contributor)]);

    [Then(@"^l'onglet d'(\S+) dit à Lucas que ce droit lui manque dans (\S+)$")]
    public async Task TheTabTellsTheMissingRight(string api, string team)
    {
        var tab = await new ReadPartnerOpeningsUseCase(catalogue, PartnerContentOf.Nothing, companies, journal, Rights(Internal("Lucas", team)))
            .HandleAsync(new ReadPartnerOpeningsQuery(new ApiName(api)), Token);
        Assert.Equal((false, new TeamSpaceId(team)), (tab.Changeable, tab.MissingRightIn));
    }

    private static Domain.Access.SpaceRoles Naming(string team, RoleHolder holder, SpaceRole role)
    {
        var undecided = Domain.Access.SpaceRoles.Of(new TeamSpaceId(team), []);
        return undecided.Decide(holder, role, new RoleTrace("Thomas", DateTimeOffset.UnixEpoch)) is { } decision ? Domain.Access.SpaceRoles.Of(undecided.Space, [decision]) : undecided;
    }

    private static PersonEmail Address(string name) => PersonEmail.Named(name.Replace('è', 'e') + "@acme.example")!;

    [When(@"^(Karim|Lucas), de (\S+), tente d'ouvrir (\S+) à Lumen Bank le (\S+) à (\S+)$")]
    public async Task TriesToOpen(string name, string team, string api, string day, string time) =>
        await TryAsync(() => DecideAsync(Internal(name, team), api, LumenBank.Id.Value, PartnerDecisionKind.Opening, day, time));

    [When(@"^Inès, de (\S+), tente d'ouvrir (\S+) à Orion Credit le (\S+) à (\S+)$")]
    public async Task InesTriesToOpenToAnUnknownCompany(string team, string api, string day, string time) =>
        await TryAsync(() => DecideAsync(Internal("Inès", team), api, "orion-credit", PartnerDecisionKind.Opening, day, time));

    [Given(@"^le compte de Léa chez Lumen Bank porte aussi le groupe « (\S+) »$")]
    public void LeaAlsoCarries(string group) => lea = Partner(group);

    [When(@"^Léa, connectée par « Se connecter avec Lumen Bank », ouvre le « Portail partenaires »$")]
    public void LeaOpensThePortal()
    {
        // The reading is asserted by the step that follows.
    }

    [Then(@"^la liste des API de Lumen Bank est vide$")]
    public async Task TheListOfLumenBankIsEmpty()
    {
        var portal = await new ReadPartnerCatalogueUseCase(views, companies, Rights(lea)).HandleAsync(new ReadPartnerCatalogueQuery(), Token);
        Assert.Equal(("lumen-bank", "Lumen Bank"), (portal.Company, portal.Name));
        Assert.Empty(portal.Apis);
    }

    [Then(@"^Léa voit au « Portail partenaires » le seul (\S+), version (\S+), « vérifiée le (\S+) »$")]
    public async Task LeaSeesTheOnlyApi(string api, string version, string day)
    {
        var portal = await new ReadPartnerCatalogueUseCase(views, companies, Rights(lea)).HandleAsync(new ReadPartnerCatalogueQuery(), Token);
        var shown = Assert.Single(portal.Apis);
        Assert.Equal((api, version), (shown.Name, shown.Version));
        Assert.Equal("vérifiée le " + day, French.Text("ui.partnerPortal.verified", shown.VerifiedAt.ToString(Day, CultureInfo.InvariantCulture)));
        var page = await ReadPageAsync(api);
        Assert.Equal((shown.Name, shown.Version, shown.VerifiedAt), (page.Name, page.Version, page.VerifiedAt));
    }

    [Then(@"^Inès voit dans le journal de décisions d'(\S+) la ligne « (.+) »$")]
    public async Task InesSeesTheLine(string api, string line)
    {
        var lines = await LinesAsync(api, Internal("Inès", "payments-team"));
        Assert.Equal(line, lines[0]);
    }

    [Then(@"^le journal de décisions d'(\S+) ne garde que la ligne « (.+) »$")]
    public async Task TheJournalKeepsOnly(string api, string line) =>
        Assert.Equal([line], await LinesAsync(api, Internal("Inès", "payments-team")));

    [Then(@"^Inès voit dans le journal de décisions de (\S+) la ligne « (.+) »$")]
    public async Task InesSeesTheLineOfHerTeam(string team, string line) =>
        Assert.Equal(line, (await TeamLinesAsync(team, Internal("Inès", team)))[0]);

    [Then(@"^le journal de décisions de (\S+) ne garde que la ligne « (.+) »$")]
    public async Task TheJournalOfTheTeamKeepsOnly(string team, string line) =>
        Assert.Equal([line], await TeamLinesAsync(team, Internal("Inès", team)));

    [Then(@"^Karim, de (\S+), ne peut pas lire le journal de décisions de (\S+)$")]
    public async Task KarimCannotReadTheJournalOf(string own, string team) =>
        await Assert.ThrowsAsync<NotATeamSpaceMemberException>(() => TeamLinesAsync(team, Internal("Karim", own)));

    [Then(@"^Léa ne peut pas lire le journal de décisions de (\S+)$")]
    public async Task LeaCannotReadTheJournalOf(string team) =>
        await Assert.ThrowsAsync<NotAnInternalUserException>(() => TeamLinesAsync(team, Partner(team)));

    [Then(@"^le journal de décisions d'(\S+) est vide$")]
    public async Task TheJournalIsEmpty(string api) => Assert.Empty(await LinesAsync(api, Internal("Inès", "payments-team")));

    [When(@"^Léa ouvre l'adresse de la page d'(\S+), puis celle d'(\S+)$")]
    public async Task LeaOpensTwoAddresses(string first, string second)
    {
        answers.Add(await Assert.ThrowsAsync<PartnerPageNotFoundException>(() => ReadPageAsync(first)));
        answers.Add(await Assert.ThrowsAsync<PartnerPageNotFoundException>(() => ReadPageAsync(second)));
    }

    [Then(@"^les deux adresses répondent la même page « (.+) », sans aucun nom$")]
    public void BothAnswerTheSamePage(string page)
    {
        Assert.Equal(2, answers.Count);
        Assert.All(answers, answer => Assert.Equal(page, French.Text(answer.Message)));
        Assert.Equal(answers[0].Message, answers[1].Message);
        Assert.All(answers, answer => Assert.DoesNotContain("acme", answer.Message, StringComparison.Ordinal));
    }

    [Then(@"^Léa cherche « (\S+) » au « Portail partenaires » et ne trouve rien, comme pour « (\S+) »$")]
    public async Task LeaSearchesAndFindsNothing(string term, string nowhere)
    {
        var search = new SearchPartnerCatalogueUseCase(views, Rights(lea));
        var found = await search.HandleAsync(new SearchPartnerCatalogueQuery(term), Token);
        Assert.Empty(found.Results);
        Assert.Equal(found.Results, (await search.HandleAsync(new SearchPartnerCatalogueQuery(nowhere), Token)).Results);
        Assert.Single((await search.HandleAsync(new SearchPartnerCatalogueQuery("payments"), Token)).Results);
    }

    [Then(@"^l'adresse de la page d'(\S+) répond la même page « (.+) » que celle d'(\S+)$")]
    public async Task TheAddressAnswersAsOneThatExistsNowhere(string api, string page, string nowhere)
    {
        var closed = await Assert.ThrowsAsync<PartnerPageNotFoundException>(() => ReadPageAsync(api));
        var missing = await Assert.ThrowsAsync<PartnerPageNotFoundException>(() => ReadPageAsync(nowhere));
        Assert.Equal((page, page), (French.Text(closed.Message), French.Text(missing.Message)));
    }

    [When(@"^Léa ouvre le catalogue interne$")]
    public async Task LeaOpensTheInternalCatalogue() =>
        await TryAsync(() => new ReadCatalogueUseCase(catalogue, new NoKeptOperations(), new StalenessThreshold(TimeSpan.FromDays(7)), clock, Rights(lea))
            .HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.Mine, null), Token));

    [Then(@"^elle est refusée comme personne d'une entreprise partenaire$")]
    public void SheIsRefusedAsAPartner() => Assert.Equal(NotAnInternalUserException.Reason, refusal);

    [Then(@"^elle n'appartient à aucune équipe interne$")]
    public void SheBelongsToNoTeam()
    {
        var rights = Rights(lea);
        Assert.Empty(rights.TeamSpaces());
        Assert.Throws<NotATeamSpaceMemberException>(() => rights.RequireTeamMember(new TeamSpaceId("payments-team")));
        Assert.Equal(LumenBank.Id, rights.PartnerCompany());
    }

    [Then(@"^Léa ne peut pas ouvrir (\S+) à Lumen Bank, réservé à l'équipe propriétaire$")]
    public async Task LeaCannotOpen(string api)
    {
        await Assert.ThrowsAsync<PartnerOpeningReservedToOwnerTeamException>(() => DecideAsync(lea, api, LumenBank.Id.Value, PartnerDecisionKind.Opening, "2026-12-10", "10:00"));
        Assert.Empty(await journal.ReadAsync(Token));
    }

    [Then(@"^l'ouverture est refusée avec « (.+) »$")]
    public void TheOpeningIsRefusedWith(string text) => Assert.Contains(text, refusal, StringComparison.Ordinal);

    private async Task DecideAsync(ClaimsPrincipal person, string api, string company, PartnerDecisionKind kind, string day, string time)
    {
        clock.Now = At(day, time);
        var move = new PartnerMove(new PartnerOpening(new ApiName(api), new PartnerCompanyId(company)), kind);
        await new DecidePartnerOpeningUseCase(catalogue, companies, journal, clock, Rights(person))
            .HandleAsync(new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), move, new PartnerDecider(person.Identity!.Name!)), Token);
    }

    private async Task TryAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception refused) when (refused is NotAnInternalUserException or PartnersManagementMissingException or PartnerOpeningReservedToOwnerTeamException or PartnerCompanyUnknownException)
        {
            refusal = refused switch
            {
                PartnerOpeningReservedToOwnerTeamException owner => French.Text(refused.Message, owner.Api.Value),
                PartnersManagementMissingException missing => French.Text(refused.Message, missing.TeamSpace),
                PartnerCompanyUnknownException unknown => French.Text(refused.Message, unknown.Company),
                _ => refused.Message,
            };
        }
    }

    private async Task<PartnerApiPageViewModel> ReadPageAsync(string api) =>
        await new ReadPartnerApiUseCase(views, Rights(lea)).HandleAsync(new ReadPartnerApiQuery(api), Token);

    private async Task<List<string>> LinesAsync(string api, ClaimsPrincipal person)
    {
        var openings = await new ReadPartnerOpeningsUseCase(catalogue, PartnerContentOf.Nothing, companies, journal, Rights(person)).HandleAsync(new ReadPartnerOpeningsQuery(new ApiName(api)), Token);
        return [.. openings.Decisions.Select(decision => French.Text("ui.partners.decision", decision.By, decision.At.ToString(Day, CultureInfo.InvariantCulture),
            decision.CompanyName, French.Text(decision.Kind == PartnerDecisionKind.Opening ? "ui.partners.decision.opening" : "ui.partners.decision.closing")))];
    }

    /// <summary>
    /// The lines of the decision journal of the team, as its overview writes those of the openings: who, what, the day.
    /// </summary>
    private async Task<List<string>> TeamLinesAsync(string team, ClaimsPrincipal person)
    {
        var listed = await new ListTeamPartnerDecisionsUseCase(catalogue, companies, journal, NoRecettes.Instance, Rights(person))
            .HandleAsync(new ListTeamPartnerDecisionsQuery(new TeamSpaceId(team)), Token);
        return [.. listed.Decisions.Select(decision => decision.By + " " + French.Text(
            decision.Kind == PartnerDecisionKind.Opening ? "ui.overview.log.partner_opening" : "ui.overview.log.partner_closing", decision.Api.Value, decision.CompanyName)
            + " · " + decision.At.ToString(Day, CultureInfo.InvariantCulture))];
    }

    /// <summary>The rights of this identity as the real adapter reads them, Lumen Bank's issuer federated.</summary>
    private ClaimsUserAuthorization Rights(ClaimsPrincipal person) =>
        new ClaimsUserAuthorization(() => person, "foundry-admins", () => PartnersOf.Federated(LumenBank, LumenIssuer), () => InstanceRights.Of(roles, []));

    /// <summary>A person of an internal team, signed in through the internal issuer.</summary>
    private static ClaimsPrincipal Internal(string name, string team) =>
        new(new ClaimsIdentity([new Claim("preferred_username", name), new Claim("groups", team), new Claim("email", Address(name).Value), new Claim("email_verified", "true")], "Bearer", "preferred_username", "groups"));

    /// <summary>Léa, signed in through « Se connecter avec Lumen Bank »: the federated issuer, her company in her groups, and these other groups.</summary>
    private static ClaimsPrincipal Partner(params string[] groups) =>
        new(new ClaimsIdentity(
            [new Claim("preferred_username", "Léa"), new Claim("iss", LumenIssuer), new Claim("groups", "partner:lumen-bank"), .. groups.Select(group => new Claim("groups", group))],
            "Bearer", "preferred_username", "groups"));

    private static CatalogueEntry Entry(string name, string version, string team) =>
        new(new ServedApi(ApiIdentity.Of(name, version), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(null)));

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
