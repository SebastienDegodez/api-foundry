using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// Composition of the user's rights (<see cref="IUserAuthorization"/>): the entry point gives how to find the current user
/// (the identity of the HTTP request), the setting <c>foundry.admin.group</c> (<c>FOUNDRY_ADMIN_GROUP</c>, default
/// <c>foundry-admins</c>) names the administrators' group, and the partner companies the entry point knows (FR-603) name the
/// federated issuers whose identities are partners', the rights it read for the request (A2.2) what each group and each person may do. Also the issuers that may federate one (<see cref="IPartnerIssuerSettings"/>).
/// </summary>
public static class UserAuthorizationModule
{
    /// <summary>The setting naming the OIDC group of the instance's administrators.</summary>
    public const string AdministratorsGroupSetting = "foundry.admin.group";

    /// <summary>
    /// The claim by which Foundry names the provider of a person signed in without OpenID Connect (GitHub), whose identity has no issuer:
    /// kept apart from <c>iss</c>, which tells the partner companies.
    /// </summary>
    public const string ProviderClaim = "foundry_provider";

    private const string DefaultAdministratorsGroup = "foundry-admins";

    public static IServiceCollection AddUserAuthorizationModule(
        this IServiceCollection services, IConfiguration configuration, Func<IServiceProvider, ClaimsPrincipal> currentUser,
        Func<IServiceProvider, PartnerCompanies> partners, Func<IServiceProvider, InstanceRights> rights)
    {
        // A value that is no boolean stops the start, rather than the first declaration.
        _ = AllowsTestNetwork(configuration);
        var group = AdministratorsGroupOf(configuration);
        services.TryAddSingleton<IUserAuthorization>(provider => new ClaimsUserAuthorization(() => currentUser(provider), group, () => partners(provider), () => rights(provider)));
        services.TryAddSingleton<IRightsReadAgain>(provider => new RightsReadAgain(
            provider.GetRequiredService<IKeptRolesGateway>(), provider.GetRequiredService<IKeptApiRightsGateway>(), provider.GetRequiredService<IArchivedSpaces>(),
            now => new ClaimsUserAuthorization(() => currentUser(provider), group, () => partners(provider), () => now)));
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
        var group = AdministratorsGroupOf(configuration);
        services.AddSpaceArchives(configuration);
        services.TryAddSingleton<IFormerTeamSpaces>(provider => new FormerTeamSpaces(
            new ClaimsUserAuthorization(() => currentUser(provider), group, () => partners(provider), () => whole(provider)), provider.GetRequiredService<IArchivedSpaces>()));
        return services;
    }

    /// <summary>The group of the administrators of the instance.</summary>
    internal static string AdministratorsGroupOf(IConfiguration configuration) =>
        FoundrySettings.Text(configuration, AdministratorsGroupSetting) is { Length: > 0 } named ? named : DefaultAdministratorsGroup;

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
    /// an internal one when <paramref name="company"/> is none. The mark is Foundry's alone: one the token carried, whatever
    /// its case, is dropped. An identity marked is never read as an internal one, even once its company is known no more.
    /// </summary>
    public static void MarkPartner(ClaimsPrincipal user, PartnerCompanyId? company)
    {
        ArgumentNullException.ThrowIfNull(user);
        foreach (var identity in user.Identities)
        {
            foreach (var claimed in identity.Claims.Where(ClaimsUserAuthorization.IsPartnerMark).ToList())
            {
                identity.RemoveClaim(claimed);
            }
        }

        if (company is not null)
        {
            user.Identities.First().AddClaim(new Claim(ClaimsUserAuthorization.PartnerClaim, PartnerCompanyId.GroupPrefix + company.Text));
        }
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
