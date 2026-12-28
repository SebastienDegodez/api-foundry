using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Security;
using Reqnroll;

// Bindings of identity-provider.feature (PRD-access A1.7): the person is read from the claims of their identity, as a request does.
namespace Foundry.UnitTest.IdentityProvider;

[Binding]
[Scope(Tag = "identity-provider")]
public sealed class IdentityProviderSteps
{
    private readonly List<Claim> claims = [];
    private InstanceAdministrators administrators = new("foundry-admins", []);
    private AdmittedGitHub? github;
    private IdentityProviderViewModel? read;
    private Exception? refusal;

    [Given(@"^(Nadia|Claire) connectée par le fournisseur OIDC (\S+) avec les groupes «(.*)»$")]
    public void SignedInByOidc(string person, string issuer, string groups) =>
        SignIn([new("iss", issuer), new("sub", "7c1e"), new("name", person + " Platform")], person, groups);

    [Given(@"^Nadia connectée par GitHub avec les équipes « (.*) »$")]
    public void SignedInByGitHub(string teams)
    {
        administrators = new InstanceAdministrators("acme/platform", []);
        SignIn([new(UserAuthorizationModule.ProviderClaim, "https://api.github.com/"), new("sub", "4242"), new("name", "Nadia Platform")], "Nadia", teams);
    }

    [Given(@"^une instance connectée à GitHub qui admet les organisations « (.+) »$")]
    public void ConnectedToGitHub(string organisations) => github = new AdmittedGitHub("https://github.com/", organisations.Split(", "));

    [Given(@"^(?:que )?le fournisseur n'envoie pas la revendication (\S+)$")]
    public void NotSent(string claim) => claims.RemoveAll(sent => sent.Type == claim);

    [Given(@"^(?:que )?ce fournisseur envoie aussi la revendication (\S+)$")]
    public void SentToo(string claim) => claims.Add(new Claim(claim, "https://api.github.com/"));

    [Given(@"^(?:que )?la configuration nomme Nadia administratrice par son e-mail, que le fournisseur a vérifié$")]
    public void NamedByAddress()
    {
        claims.Add(new Claim(ClaimsUserAuthorization.EmailVerifiedClaim, "true"));
        administrators = new InstanceAdministrators(administrators.Group, [PersonEmail.Named("nadia@acme.example")!]);
    }

    [When(@"^(?:Nadia|Claire) lit le fournisseur d'identité$")]
    public void Reads()
    {
        var identity = new ClaimsPrincipal(new ClaimsIdentity(claims, "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim));
        var rights = new ClaimsUserAuthorization(() => identity, administrators, () => PartnerCompanies.None, () => InstanceRights.Undecided);
        refusal = Record.Exception(() => read = new ReadIdentityProviderUseCase(new ReceivedIdentity(() => identity, github), rights).Handle());
    }

    [Then(@"^elle lit un fournisseur « (\S+) » à l'adresse ([^\s,]+), sans organisation$")]
    public void ReadsProvider(string kind, string address) => ReadsProvider(kind, address, string.Empty);

    [Then(@"^elle lit un fournisseur « (\S+) » à l'adresse ([^\s,]+), avec les organisations « (.+) »$")]
    public void ReadsProvider(string kind, string address, string organisations) =>
        Assert.Equal((kind, address, organisations), (read!.Provider.Kind, read.Provider.Address, string.Join(", ", read.Provider.Organisations)));

    [Then(@"^elle lit « (\S+) · (.+) · (.+) »$")]
    public void ReadsPerson(string id, string name, string email) =>
        Assert.Equal((id, name, email), (read!.Person.Id, read.Person.Name ?? "rien", read.Person.Email ?? "rien"));

    [Then(@"^elle lit les groupes « (.+) »$")]
    public void ReadsGroups(string groups) => Assert.Equal(groups, string.Join(", ", read!.Person.Groups));

    [Then(@"^elle ne lit aucun groupe$")]
    public void ReadsNoGroup() => Assert.Empty(read!.Person.Groups);

    [Then(@"^c'est refusé : administrateur requis$")]
    public void Refused()
    {
        Assert.IsType<NotAnAdministratorException>(refusal);
        Assert.Null(read);
    }

    private void SignIn(Claim[] provider, string person, string groups)
    {
        var login = person.ToLowerInvariant();
        claims.AddRange([.. provider, new("preferred_username", login), new("email", login + "@acme.example")]);
        claims.AddRange(groups.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(group => new Claim(ClaimsUserAuthorization.GroupsClaim, group)));
    }
}
