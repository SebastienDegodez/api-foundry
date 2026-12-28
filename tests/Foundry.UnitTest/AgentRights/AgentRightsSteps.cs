using System.Security.Claims;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Security;
using Reqnroll;

// Bindings of agent-rights.feature (PRD-access, principle 5): the same person, once by themselves and once by an agent they connected,
// each read from the claims of the identity as a request does.
namespace Foundry.UnitTest.AgentRights;

[Binding]
[Scope(Tag = "agent-rights")]
public sealed class AgentRightsSteps
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ApiName Cart = new("cart-api");
    private static readonly RoleTrace Decided = new("Nadia", new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));

    private readonly List<Claim> claims = [];
    private readonly List<Domain.Access.SpaceRoles> roles = [];
    private readonly List<Domain.Access.ApiRights> given = [];
    private string consented = "payments-team";
    private string[] pages = [];
    private ClaimsPrincipal presented = new();

    [Given(@"^Nadia, administratrice de l'instance par son (groupe|e-mail)$")]
    public void Nadia(string means)
    {
        if (means == "groupe")
        {
            claims.Add(new Claim(ClaimsUserAuthorization.GroupsClaim, "foundry-admins"));
            return;
        }

        SignedInAs("nadia@acme.example");
    }

    [Given(@"^Inès, administratrice de l'espace payments-team$")]
    public void Ines() => roles.Add(Role(SignedInAs("ines@acme.example"), SpaceRole.Administrator));

    [Given(@"^Karim, à qui on a confié la gestion de cart-api$")]
    public void Karim()
    {
        var karim = SignedInAs("karim@acme.example");
        roles.Add(Role(karim, SpaceRole.Contributor));
        given.Add(Domain.Access.ApiRights.Of(Payments, [new ApiRightDecision(new ApiRightChange(new HeldApi(karim, Cart), new ApiRightReplacement(null, ApiRight.Manage)), Decided)]));
    }

    [Given(@"^un agent autorisé pour « (.+) »$")]
    public void Consented(string space) => consented = space;

    [Then(@"^elle administre l'instance$")]
    public void AdministersTheInstance() => Person().RequireAdministrator();

    [Then(@"^son agent n'administre pas l'instance$")]
    public void AgentAdministersNoInstance()
    {
        Assert.False(Agent().AdministersTheInstance());
        Assert.Throws<NotAnAdministratorException>(Agent().RequireAdministrator);
    }

    [Then(@"^elle administre les espaces « (.+) »$")]
    public void AdministersSpaces(string spaces) => Assert.Equal(spaces, Names(Person().AdministeredTeamSpaces()));

    [Then(@"^son agent n'administre aucun espace$")]
    public void AgentAdministersNoSpace() => Assert.Empty(Agent().AdministeredTeamSpaces());

    [Then(@"^elle gère l'API cart-api pour les espaces « (.+) »$")]
    public void ManagesTheApi(string spaces) => Assert.Equal(spaces, Names(Person().ManageableTeamSpaces(Cart)));

    [Then(@"^son agent ne gère l'API cart-api pour aucun espace$")]
    public void AgentManagesNoApi() => Assert.Empty(Agent().ManageableTeamSpaces(Cart));

    [Then(@"^son agent lit et change l'espace payments-team, et l'API cart-api$")]
    public void AgentContributes()
    {
        Assert.Equal([Payments], Agent().TeamSpaces());
        Agent().RequireChange(Payments);
        Agent().RequireChange(Payments, Cart);
    }

    [Then(@"^son agent est autorisé pour l'espace payments-team$")]
    public void AgentIsConsented() => Assert.Equal(Payments, Agent().ConsentedTeamSpace());

    [Given(@"^aucun client déclaré comme celui d'une page$")]
    public void NoPage() => pages = [];

    [Given(@"^les clients « (.+) » déclarés comme ceux d'une page$")]
    public void Pages(string clients) => pages = clients.Split(", ");

    [Given(@"^un jeton qui porte aussi « (.+) » à « (.+) »$")]
    public void AlsoCarries(string claim, string value) => claims.Add(new Claim(claim, value));

    [When(@"^un programme présente son jeton, du client « ([^»]+) »$")]
    public void Presents(string client) => PresentsNamed(client, "azp");

    [When(@"^un programme présente son jeton, du client « ([^»]+) » nommé par « (.+) »$")]
    public void PresentsNamed(string client, string claim)
    {
        presented = IdentityOf([.. claims, new("iss", "https://sso.acme.example"), new("sub", "42"), new(claim, client)]);
        UserAuthorizationModule.MarkProgram(presented, pages);
    }

    [When(@"^elle se connecte à la page web$")]
    public void SignsIn()
    {
        presented = IdentityOf(claims);
        UserAuthorizationModule.MarkPartner(presented, null);
    }

    [Then(@"^(?:ce jeton|la page web) administre l'instance$")]
    public void TokenAdministers() => Assert.True(Token().AdministersTheInstance());

    [Then(@"^ce jeton n'administre pas l'instance$")]
    public void TokenAdministersNoInstance() => Assert.False(Token().AdministersTheInstance());

    [Then(@"^ce jeton n'administre aucun espace$")]
    public void TokenAdministersNoSpace() => Assert.Empty(Token().AdministeredTeamSpaces());

    [Then(@"^ce jeton ne gère l'API cart-api pour aucun espace$")]
    public void TokenManagesNoApi() => Assert.Empty(Token().ManageableTeamSpaces(Cart));

    [Then(@"^ce jeton n'est pas la personne connectée$")]
    public void TokenIsNotThePerson()
    {
        Assert.NotNull(ReadingOf(IdentityOf(presented.Claims.Where(claim => claim.Type != ClaimsUserAuthorization.ProgramClaim))));
        Assert.Null(ReadingOf(presented));
    }

    [Then(@"^ce jeton lit et change l'espace payments-team, et l'API cart-api$")]
    public void TokenContributes()
    {
        Assert.Equal([Payments], Token().TeamSpaces());
        Token().RequireChange(Payments);
        Token().RequireChange(Payments, Cart);
    }

    private PersonEmail SignedInAs(string address)
    {
        claims.AddRange([new(ClaimsUserAuthorization.EmailClaim, address), new(ClaimsUserAuthorization.EmailVerifiedClaim, "true")]);
        return PersonEmail.Named(address)!;
    }

    private ClaimsUserAuthorization Person() => RightsOf(claims);

    private ClaimsUserAuthorization Agent() => RightsOf([.. claims, new(ClaimsUserAuthorization.ConsentClaim, consented)]);

    private PersonReading? ReadingOf(ClaimsPrincipal user) => new PersonSignedIn(() => user, () => Decided.At, RightsOf(user), TimeProvider.System).Read();

    private ClaimsUserAuthorization Token() => RightsOf(presented);

    private static ClaimsPrincipal IdentityOf(IEnumerable<Claim> identity) => new(new ClaimsIdentity(identity, "test", "sub", ClaimsUserAuthorization.GroupsClaim));

    private ClaimsUserAuthorization RightsOf(IEnumerable<Claim> identity) => RightsOf(IdentityOf(identity));

    private ClaimsUserAuthorization RightsOf(ClaimsPrincipal user) =>
        new(() => user, new InstanceAdministrators("foundry-admins", [PersonEmail.Named("nadia@acme.example")!]),
            () => PartnerCompanies.None, () => InstanceRights.Of(InstanceRoles.Of(roles), given));

    private static Domain.Access.SpaceRoles Role(PersonEmail person, SpaceRole role) =>
        Domain.Access.SpaceRoles.Of(Payments, [new RoleDecision(new RoleChange(person, new RoleReplacement(null, role)), Decided)]);

    private static string Names(IEnumerable<TeamSpaceId> spaces) => string.Join(", ", spaces.Select(space => space.Value));
}
