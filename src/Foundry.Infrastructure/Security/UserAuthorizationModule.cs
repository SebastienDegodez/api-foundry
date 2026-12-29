using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// Composition of the user's rights (<see cref="IUserAuthorization"/>): the entry point gives how to find the current user
/// (the identity of the HTTP request), the settings <c>foundry.admin.group</c> and <c>foundry.admin.emails</c> name the administrators
/// (<see cref="InstanceAdministrators"/>), and the partner companies the entry point knows (FR-603) name the
/// federated issuers whose identities are partners', the rights it read for the request (A2.2) what each group and each person may do. Also the issuers that may federate one (<see cref="IPartnerIssuerSettings"/>).
/// </summary>
public static class UserAuthorizationModule
{
    /// <summary>
    /// The claim by which Foundry names the provider of a person signed in without OpenID Connect (GitHub), whose identity has no issuer:
    /// kept apart from <c>iss</c>, which tells the partner companies.
    /// </summary>
    public const string ProviderClaim = "foundry_provider";

    public static IServiceCollection AddUserAuthorizationModule(
        this IServiceCollection services, IConfiguration configuration, Func<IServiceProvider, ClaimsPrincipal> currentUser,
        Func<IServiceProvider, PartnerCompanies> partners, Func<IServiceProvider, InstanceRights> rights)
    {
        // A value that is no boolean, or no e-mail address, stops the start, rather than the first request that needs it.
        _ = AllowsTestNetwork(configuration);
        var administrators = InstanceAdministrators.Of(configuration);
        services.TryAddSingleton<IUserAuthorization>(provider => new ClaimsUserAuthorization(() => currentUser(provider), administrators, () => partners(provider), () => rights(provider)));
        services.TryAddSingleton<IRightsReadAgain>(provider => new RightsReadAgain(
            provider.GetRequiredService<IKeptRolesGateway>(), provider.GetRequiredService<IKeptApiRightsGateway>(), provider.GetRequiredService<IArchivedSpaces>(),
            now => new ClaimsUserAuthorization(() => currentUser(provider), administrators, () => partners(provider), () => now)));
        services.TryAddSingleton<IPartnerIssuerSettings>(provider => new InstancePartnerIssuers(configuration, () => currentUser(provider)));
        return services;
    }

    /// <summary>
    /// What the identity provider sent of the current user (A1.7); <paramref name="github"/> gives the web address of the GitHub the web page
    /// signs in at and the organisations whose members may, none when it signs in elsewhere.
    /// </summary>
    public static IServiceCollection AddReceivedIdentity(
        this IServiceCollection services, Func<IServiceProvider, ClaimsPrincipal> currentUser, (string Address, IReadOnlyCollection<string> Organisations)? github)
    {
        var admitted = github is var (address, organisations) ? new AdmittedGitHub(address, organisations) : null;
        services.TryAddSingleton<IReceivedIdentity>(provider => new ReceivedIdentity(() => currentUser(provider), admitted));
        services.TryAddSingleton<ReadIdentityProviderUseCase>();
        return services;
    }

    /// <summary>
    /// The archived team spaces the current user had a role in (A2.2): the same user and partner companies as above, and <paramref name="whole"/>,
    /// the rights it read for the request as if no space were archived.
    /// </summary>
    public static IServiceCollection AddFormerTeamSpaces(
        this IServiceCollection services, IConfiguration configuration, Func<IServiceProvider, ClaimsPrincipal> currentUser,
        Func<IServiceProvider, PartnerCompanies> partners, Func<IServiceProvider, InstanceRights> whole)
    {
        var administrators = InstanceAdministrators.Of(configuration);
        services.AddSpaceArchives(configuration);
        services.TryAddSingleton<IFormerTeamSpaces>(provider => new FormerTeamSpaces(
            new ClaimsUserAuthorization(() => currentUser(provider), administrators, () => partners(provider), () => whole(provider)), provider.GetRequiredService<IArchivedSpaces>()));
        return services;
    }

    /// <summary>
    /// The rights of the person who runs the command line on their own folder: a contributor of its team space alone. The run keeps
    /// everything in their folder, so there is no instance whose roles could say otherwise.
    /// </summary>
    public static IUserAuthorization ContributorOf(TeamSpaceId teamSpace)
    {
        ArgumentNullException.ThrowIfNull(teamSpace);
        var person = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimsUserAuthorization.GroupsClaim, teamSpace.Value)], "command line"));
        return new ClaimsUserAuthorization(() => person, string.Empty, () => PartnerCompanies.None, () => InstanceRights.Undecided);
    }

    /// <summary>
    /// Marks the identity the entry point has just validated as one of this partner company (<c>partner:</c> and
    /// <see cref="PartnerCompanyId.Text"/>, so that a company declared again never reads the marks of the former one), or as
    /// an internal one when <paramref name="company"/> is none. The marks are Foundry's alone: one the token carried, this one or that of
    /// <see cref="MarkProgram"/>, whatever its case, is dropped. An identity marked is never read as an internal one, even once its company is known no more.
    /// </summary>
    public static void MarkPartner(ClaimsPrincipal user, PartnerCompanyId? company)
    {
        ArgumentNullException.ThrowIfNull(user);
        DropMarks(user, ClaimsUserAuthorization.IsPartnerMark);
        DropMarks(user, ClaimsUserAuthorization.IsProgramMark);

        if (company is not null)
        {
            user.Identities.First().AddClaim(new Claim(ClaimsUserAuthorization.PartnerClaim, PartnerCompanyId.GroupPrefix + company.Text));
        }
    }

    /// <summary>
    /// Marks the identity the entry point has just read from a token as presented by a program, which does not administer (PRD-access, principle 5):
    /// a token says who the person is, not whether they are the one who acts. A token of one of <paramref name="personClients"/>, the clients of the
    /// pages where the person acts themselves (Microcks embedding the element) or of a script allowed to administer, is left as it is. The mark is Foundry's alone: one the token
    /// carried is dropped.
    /// </summary>
    public static void MarkProgram(ClaimsPrincipal user, IReadOnlyCollection<string> personClients)
    {
        ArgumentNullException.ThrowIfNull(user);
        DropMarks(user, ClaimsUserAuthorization.IsProgramMark);

        if (ClientOf(user) is not { } client || !personClients.Contains(client, StringComparer.Ordinal))
        {
            user.Identities.First().AddClaim(new Claim(ClaimsUserAuthorization.ProgramClaim, "true"));
        }
    }

    private static void DropMarks(ClaimsPrincipal user, Predicate<Claim> isMark)
    {
        foreach (var identity in user.Identities)
        {
            foreach (var claimed in identity.Claims.Where(claim => isMark(claim)).ToList())
            {
                identity.RemoveClaim(claimed);
            }
        }
    }

    /// <summary>The client the provider issued the token to, under the first of the names the providers give it.</summary>
    private static string? ClientOf(ClaimsPrincipal user) => (user.FindFirst("azp") ?? user.FindFirst("client_id") ?? user.FindFirst("appid"))?.Value;

    /// <summary>
    /// The identity of a call an agent makes for this person (A6.5), bounded in every answer of <see cref="IUserAuthorization"/> by what the person
    /// ticked for it.
    /// </summary>
    public static ClaimsPrincipal AgentOf(ClaimsPrincipal person, AgentRights rights)
    {
        ArgumentNullException.ThrowIfNull(person);
        return AgentIdentity.Of(person, rights);
    }

    /// <summary>Whether this identity is that of an agent (<see cref="AgentOf"/>).</summary>
    public static bool IsAgent(ClaimsPrincipal user) => AgentIdentity.Is(user);

    /// <summary>Who this identity is and the client its token was issued to; none when it does not say who, or names a client that cannot be read.</summary>
    public static PersonAgent? AgentNamedBy(ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return PersonNamedBy(user) is { } person && AgentClient.Named(ClientOf(user)) is { } client ? new PersonAgent(person, client) : null;
    }

    /// <summary>Whether the token of this identity was issued to this client.</summary>
    public static bool IsOfClient(ClaimsPrincipal user, string client)
    {
        ArgumentNullException.ThrowIfNull(user);
        return string.Equals(ClientOf(user), client, StringComparison.Ordinal);
    }

    /// <summary>Who this identity is: its issuer and the identifier that issuer gives it; none without both.</summary>
    public static PersonId? PersonNamedBy(ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return user.FindFirst(ClaimsUserAuthorization.IssuerClaim)?.Value is { Length: > 0 } issuer && user.FindFirst("sub")?.Value is { Length: > 0 } subject ? new PersonId(issuer, subject) : null;
    }

    /// <summary>The authentication type of the identities <see cref="PersonOf"/> gives, and the scheme that checks the personal tokens.</summary>
    public const string PersonalTokens = PersonalTokenIdentity.Type;

    /// <summary>
    /// The identity of a call made with a personal token (A6.1): the person as they were last read, bounded in every answer of
    /// <see cref="IUserAuthorization"/> by the limits of the token. <paramref name="nameClaim"/> is the claim their name is read from.
    /// </summary>
    public static ClaimsPrincipal PersonOf(TokenBearer bearer, string nameClaim) => PersonalTokenIdentity.Of(bearer, nameClaim);

    /// <summary>The partner company <see cref="MarkPartner"/> marked this identity of; none for an internal one.</summary>
    public static PartnerCompanyId? MarkedPartner(ClaimsPrincipal? user) => ClaimsUserAuthorization.MarkedPartner(user);

    /// <summary>
    /// Whether the instance is a test one, whose partner issuers may be on a private network
    /// (<c>foundry.partner-issuers.test-network</c>).
    /// </summary>
    public static bool AllowsTestNetwork(IConfiguration configuration) => InstancePartnerIssuers.AllowsTestNetwork(configuration);

    /// <summary>
    /// The channel by which the entry point reaches the provider of a partner company (FR-603): its discovery, its keys, its
    /// tokens. An administrator types the address of the issuer, and the issuer itself names the others: the channel reaches
    /// public addresses by <c>https</c> alone (<see cref="PublicNetworkChannel"/>), unless the company is seeded by the
    /// settings of the platform or the instance is a test one (<c>foundry.partner-issuers.test-network</c>).
    /// </summary>
    public static HttpMessageHandler PartnerChannelOf(IConfiguration configuration, PartnerDeclaration partner)
    {
        ArgumentNullException.ThrowIfNull(partner);
        return IsOnTestNetwork(configuration, partner) ? new SocketsHttpHandler { AllowAutoRedirect = false } : PublicNetworkChannel.Create();
    }

    /// <summary>Whether the provider of this company may be reached by <c>http</c>, on a private network.</summary>
    public static bool IsOnTestNetwork(IConfiguration configuration, PartnerDeclaration partner)
    {
        ArgumentNullException.ThrowIfNull(partner);
        return partner.IsSeeded || AllowsTestNetwork(configuration);
    }
}
