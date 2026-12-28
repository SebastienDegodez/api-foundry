using System.Security.Claims;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;

// Bindings of instance-administrators.feature (PRD-access A2.1): the rights as the entry point composes them from its settings, the
// person read from the claims of their identity.
namespace Foundry.UnitTest.AdministratorsOfTheInstance;

[Binding]
[Scope(Tag = "instance-administrators")]
public sealed class InstanceAdministratorsSteps
{
    private const string Issuer = "https://id.acme.example/realms/acme";
    private const string LumenIssuer = "https://login.lumenbank.example";
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");

    private readonly Dictionary<string, string?> settings = [];
    private ClaimsPrincipal person = new();
    private PartnerCompanies partners = PartnerCompanies.None;
    private IUserAuthorization? rights;
    private Exception? refusal;

    [Given(@"^une instance dont le groupe des administrateurs est « (.+) »$")]
    public void AdministratorsGroup(string group) => settings["FOUNDRY_ADMIN_GROUP"] = group;

    [Given(@"^une configuration qui nomme « (.+) »$")]
    public void Names(string emails) => settings["FOUNDRY_ADMIN_EMAILS"] = emails;

    [Given(@"^une configuration qui ne nomme personne$")]
    public void NamesNobody() => settings["FOUNDRY_ADMIN_EMAILS"] = string.Empty;

    [Given(@"^une personne connectée avec l'e-mail vérifié « (.+) », sans aucun groupe$")]
    public void SignedIn(string email) => SignIn(new("iss", Issuer), new("email", email), new("email_verified", "true"));

    [Given(@"^une personne connectée par GitHub avec l'e-mail vérifié « (.+) »$")]
    public void SignedInByGitHub(string email) =>
        SignIn(new(UserAuthorizationModule.ProviderClaim, "https://api.github.com/"), new("email", email), new("email_verified", "true"));

    [Given(@"^Paul connecté avec le groupe « (.+) »$")]
    public void PaulSignedIn(string group) => SignIn(new("iss", Issuer), new(ClaimsUserAuthorization.GroupsClaim, group));

    [Given(@"^une personne connectée avec l'e-mail « (.+) » dont le fournisseur dit : (non vérifié|rien|peut-être)$")]
    public void SignedInUnverified(string email, string verification)
    {
        Claim[] said = verification switch
        {
            "rien" => [],
            "non vérifié" => [new("email_verified", "false")],
            _ => [new("email_verified", verification)],
        };
        SignIn([new("iss", Issuer), new("email", email), .. said]);
    }

    [Given(@"^une personne de l'entreprise partenaire Lumen Bank connectée avec l'e-mail vérifié « (.+) »$")]
    public void PartnerSignedIn(string email)
    {
        partners = PartnersOf.Federated(LumenBank, LumenIssuer);
        SignIn(new("iss", LumenIssuer), new("email", email), new("email_verified", "true"));
    }

    [Given(@"^une personne d'une entreprise partenaire retirée, connectée avec l'e-mail vérifié « (.+) »$")]
    public void FormerPartnerSignedIn(string email)
    {
        SignIn(new("iss", LumenIssuer), new("email", email), new("email_verified", "true"));
        UserAuthorizationModule.MarkPartner(person, LumenBank.Id);
    }

    [Given(@"^un jeton personnel de « (.+) »$")]
    public void PersonalToken(string email) => person = UserAuthorizationModule.PersonOf(
        new TokenBearer(new IdentifiedPerson(new PersonId(Issuer, "7c1e"), new PersonStanding("nadia", [PersonEmail.Named(email)!])), new TokenScope(new TeamSpaceId("payments-team"), TokenAbility.Proposal)),
        "preferred_username");

    [When(@"^(?:elle|il) ouvre l'Administration$")]
    public void Opens()
    {
        Starts();
        Assert.Null(refusal);
        refusal = Record.Exception(rights!.RequireAdministrator);
    }

    [When(@"^Foundry démarre$")]
    public void Starts() => refusal = Record.Exception(() => rights = new ServiceCollection()
        .AddUserAuthorizationModule(new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), _ => person, _ => partners, _ => InstanceRights.Undecided)
        .BuildServiceProvider().GetRequiredService<IUserAuthorization>());

    [Then(@"^(?:elle|il) administre l'instance$")]
    public void Administers()
    {
        Assert.Null(refusal);
        Assert.True(rights!.AdministersTheInstance());
    }

    [Then(@"^elle n'appartient à aucun espace$")]
    public void BelongsToNoSpace() => Assert.Empty(rights!.TeamSpaces());

    [Then(@"^l'Administration est refusée$")]
    public void Refused()
    {
        Assert.IsType<NotAnAdministratorException>(refusal);
        Assert.False(rights!.AdministersTheInstance());
    }

    [Then(@"^il s'arrête et nomme « (.+) » à corriger dans (\S+)$")]
    public void Stops(string value, string setting)
    {
        var message = Assert.IsType<ArgumentException>(refusal).Message;
        Assert.StartsWith($"{setting} names {value}, which is no e-mail address", message, StringComparison.Ordinal);
    }

    private void SignIn(params Claim[] claims) =>
        person = new ClaimsPrincipal(new ClaimsIdentity(claims, "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim));
}
