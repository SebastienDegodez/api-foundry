using System.Security.Claims;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The rights of the user, read from the <c>groups</c> claim of their identity (PRD H12, §11 Isolation) and the
/// rights the administrators gave these groups, or the person by their verified address (<paramref name="rights"/>, A2.2, A2.3): a group that names a team space is contributor
/// of it until a decision says otherwise; the instance's administrators' group never names a team space. The one
/// place that reads the claims, whatever brought the identity (a bearer token of the CLI, of Microcks or of an agent, the
/// session of the web page). An identity whose issuer (<c>iss</c>) is the federated issuer of a partner company
/// (<paramref name="partners"/>, FR-603) is a partner's: none of its groups is ever read as a team space nor as the
/// administrators' group, whatever its name (« payments-team »); it belongs to that company when its groups name it
/// (<c>partner:&lt;company&gt;</c>) or when it is that of the administrator declared for it, to none otherwise. The
/// administrator is told by their e-mail address (<c>email</c>, Q3), whatever its case, unless the issuer says that it did
/// not verify it (<c>email_verified</c>). An identity Foundry marked a partner's when it validated it
/// (<see cref="PartnerClaim"/>) stays one whatever the companies known are: once its company is known no more, it belongs to
/// none and has no right, it never becomes an internal one. Who administers the instance is told by <paramref name="administrators"/> (A2.1). An identity Foundry built from a personal token (<see cref="PersonalTokenIdentity"/>,
/// A6.1) has the rights of its person bounded by the limits of the token, in every answer of this class: one team space, its permission, the administration of that space
/// only when it was given, and never the administration of the instance. An agent its person connected (<see cref="AgentIdentity"/>, A6.5) is bounded the same way by what they ticked. A program that calls with a person's token, an agent among them
/// (<see cref="IsAProgram"/>), has the rights of that person less that administration, never given as a side effect: an agent alone may be given an API or the roles of its space to administer (<see cref="AgentCharge"/>, A6.8), until a day. It also has them less the review of what is proposed (<see cref="RequireReviewer"/>).
/// </summary>
internal sealed class ClaimsUserAuthorization(
    Func<ClaimsPrincipal> currentUser, InstanceAdministrators administrators, Func<PartnerCompanies> partners, Func<InstanceRights> rights) : IUserAuthorization
{
    /// <summary>The rights of the user in an instance that names its administrators by their group alone.</summary>
    internal ClaimsUserAuthorization(Func<ClaimsPrincipal> currentUser, string administratorsGroup, Func<PartnerCompanies> partners, Func<InstanceRights> rights)
        : this(currentUser, new InstanceAdministrators(administratorsGroup, []), partners, rights)
    {
    }

    /// <summary>The claim of the user's groups: their team spaces, and the administrators' group.</summary>
    public const string GroupsClaim = "groups";

    /// <summary>The claim of an agent's token naming the team space the person consented the agent for.</summary>
    public const string ConsentClaim = "foundry_space";

    /// <summary>The claim of the issuer of the identity's token.</summary>
    public const string IssuerClaim = "iss";

    /// <summary>The claim of the e-mail address, which names the administrator of a partner company.</summary>
    public const string EmailClaim = "email";

    /// <summary>The claim by which an issuer says whether it verified the e-mail address.</summary>
    public const string EmailVerifiedClaim = "email_verified";

    /// <summary>The claim by which Foundry itself marks an identity of a partner (<see cref="UserAuthorizationModule.MarkPartner"/>), never a token.</summary>
    public const string PartnerClaim = "foundry_partner";

    /// <summary>The claim by which Foundry itself marks an identity a program presented by a token (<see cref="UserAuthorizationModule.MarkProgram"/>), never a token.</summary>
    public const string ProgramClaim = "foundry_program";

    public IReadOnlyList<TeamSpaceId> TeamSpaces() => IsAPartner() ? [] : WithoutAdministrators(Held().Roles.Spaces);

    public IReadOnlyList<TeamSpaceId> ChangeableTeamSpaces() => IsAPartner() ? [] : WithoutAdministrators(Held().Roles.ChangeableSpaces);

    public IReadOnlyList<TeamSpaceId> ChangeableTeamSpaces(ApiName api) => IsAPartner() ? [] : WithoutAdministrators(Held().SpacesChanging(api));

    public IReadOnlyList<ApiName> ApisGivenToChange(TeamSpaceId teamSpaceId) =>
        TeamSpaces().Contains(teamSpaceId) ? Held().ApisGivenToChange(teamSpaceId) : [];

    public IReadOnlyList<TeamSpaceId> ManageableTeamSpaces(ApiName api) =>
        Administering(person => person.SpacesManaging(api), (charge, person) => charge.SpacesManaging(api, person));

    public IReadOnlyList<TeamSpaceId> AdministeredTeamSpaces() =>
        Administering(person => person.Roles.ManageableSpaces, (charge, person) => charge.SpacesAdministered(person));

    public bool AdministersTheInstance() => Limits() is null && !IsAPartner() && !IsAProgram() && administrators.Include(currentUser());

    public TeamSpaceId? ConsentedTeamSpace() =>
        IsAConnectedAgent() ? Limits()?.Space : !IsAPartner() && currentUser().FindFirst(ConsentClaim)?.Value is { } space && TeamSpaceId.IsTeamSpace(space) ? new TeamSpaceId(space) : null;

    public void RequireTeamMember(TeamSpaceId teamSpaceId)
    {
        if (!TeamSpaces().Contains(teamSpaceId))
        {
            throw new NotATeamSpaceMemberException(teamSpaceId.Value);
        }
    }

    public void RequireTokenPermission(TokenAbility? needed)
    {
        if (Limits() is not { } scope)
        {
            return;
        }

        if (!TeamSpaces().Contains(scope.Space))
        {
            throw IsAConnectedAgent() ? new AgentSpaceClosedException() : new PersonalTokenRefusedException();
        }

        if (needed is not { } ability || !IsGiven(scope, ability))
        {
            throw RefusalOf(needed);
        }
    }

    public void RequireGivenToAdminister(ApiName? api)
    {
        if (IsAConnectedAgent() && (AgentIdentity.ChargeIn(currentUser()) is not { } charge || charge.Api != api))
        {
            throw new AgentMayNotAdministerException();
        }
    }

    public void RequireReviewer()
    {
        if (IsAProgram())
        {
            throw new ReviewNeedsAPersonException();
        }

        RequireTokenPermission(TokenAbility.Proposal);
    }

    public void RequireChange(TeamSpaceId teamSpaceId) => RequireChangeAmong(ChangeableTeamSpaces(), teamSpaceId);

    public void RequireChange(TeamSpaceId teamSpaceId, ApiName api) => RequireChangeAmong(ChangeableTeamSpaces(api), teamSpaceId);

    private void RequireChangeAmong(IReadOnlyList<TeamSpaceId> changeable, TeamSpaceId teamSpaceId)
    {
        RequireTeamMember(teamSpaceId);
        RequireTokenPermission(TokenAbility.Generation);
        if (!changeable.Contains(teamSpaceId))
        {
            throw new ReaderMayNotChangeException(teamSpaceId.Value);
        }
    }

    public void RequireAdministrator()
    {
        if (!AdministersTheInstance())
        {
            throw new NotAnAdministratorException();
        }
    }

    public PartnerCompanyId? PartnerCompany() =>
        IssuingPartner() is { } company && (Groups().Contains(company.Id.Group, StringComparer.Ordinal) || IsAdministeredByTheUser(company)) ? company.Id : null;

    public bool AdministersPartnerCompany() => IssuingPartner() is { } company && IsAdministeredByTheUser(company);

    public void RequireInternalUser()
    {
        if (IsAPartner())
        {
            throw new NotAnInternalUserException();
        }
    }

    /// <summary>Whether this claim is the mark of a partner, whatever the case of its name.</summary>
    internal static bool IsPartnerMark(Claim claim) => claim.Type.Equals(PartnerClaim, StringComparison.OrdinalIgnoreCase);

    internal static PartnerCompanyId? MarkedPartner(ClaimsPrincipal? user) =>
        user?.Claims.FirstOrDefault(IsPartnerMark)?.Value is { } mark ? PartnerCompanyId.Read(mark[PartnerCompanyId.GroupPrefix.Length..]) ?? throw new ArgumentException(PartnerCompanyId.NotAPartnerCompany, nameof(user)) : null;

    /// <summary>Whether the identity is a partner's, by its mark or by its issuer: never an internal one, whatever is known of its company.</summary>
    private bool IsAPartner() => MarkedPartner(currentUser()) is not null || FederatedByIssuer() is not null;

    /// <summary>
    /// Whether a program acts for the person: Foundry marked the identity so, since it was read from a token, or it is that of an agent the person
    /// connected, even when the space it names is none.
    /// </summary>
    internal static bool IsAProgram(ClaimsPrincipal user) => user.HasClaim(claim => IsProgramMark(claim) || claim.Type == ConsentClaim);

    /// <summary>Whether this claim is the mark of a program, whatever the case of its name.</summary>
    internal static bool IsProgramMark(Claim claim) => claim.Type.Equals(ProgramClaim, StringComparison.OrdinalIgnoreCase);

    private bool IsAProgram() => IsAProgram(currentUser());

    /// <summary>The company of the identity: the one whose federated issuer issued it, unless Foundry marked it another one's; none for an internal identity.</summary>
    private FederatedCompany? IssuingPartner() =>
        FederatedByIssuer() is { } company && (MarkedPartner(currentUser()) ?? company.Id) == company.Id ? company : null;

    private FederatedCompany? FederatedByIssuer() =>
        PartnerIssuer.Read(currentUser().FindFirst(IssuerClaim)?.Value) is { } issuer ? partners().FederatedBy(issuer)?.Declared : null;

    private bool IsAdministeredByTheUser(FederatedCompany company) =>
        company.IsAdministeredBy(currentUser().FindFirst(EmailClaim)?.Value) && IsVerifiedOrUnsaid(currentUser().FindFirst(EmailVerifiedClaim)?.Value);

    private static bool IsVerifiedOrUnsaid(string? verified) => verified is null || (bool.TryParse(verified, out var yes) && yes);

    private UserRights Held()
    {
        var held = HeldByThePerson();
        return Limits() is { } scope ? held.Within(scope) : held;
    }

    private UserRights HeldByThePerson() => rights().HeldBy(HoldersOf(currentUser()));

    /// <summary>
    /// The team spaces where the user administers: by themselves, or, for an agent its person connected, where the person does and gave it to the agent; none for
    /// any other program.
    /// </summary>
    private List<TeamSpaceId> Administering(Func<UserRights, IEnumerable<TeamSpaceId>> byThemselves, Func<AgentCharge, UserRights, IEnumerable<TeamSpaceId>> byTheAgent)
    {
        if (IsAPartner())
        {
            return [];
        }

        if (!IsAProgram())
        {
            return WithoutAdministrators(byThemselves(Held()));
        }

        return AgentIdentity.ChargeIn(currentUser()) is { } charge && Limits() is { } scope
            ? WithoutAdministrators(byTheAgent(charge, HeldByThePerson()).Where(space => space == scope.Space))
            : [];
    }

    /// <summary>Whether this ability was given: to administer is given to an agent apart from what it reads or proposes.</summary>
    private bool IsGiven(TokenScope scope, TokenAbility ability) =>
        ability is TokenAbility.Administration && IsAConnectedAgent() ? AgentIdentity.ChargeIn(currentUser()) is not null : scope.Holds(ability);

    /// <summary>The limits of the personal token the identity was built from, or what the person ticked for the agent that calls; none for a person who signed in.</summary>
    private TokenScope? Limits() => ScopeClaims.In(currentUser());

    /// <summary>Whether the call comes from an agent its person connected through API Foundry MCP (<see cref="AgentIdentity"/>).</summary>
    private bool IsAConnectedAgent() => AgentIdentity.Is(currentUser());

    /// <summary>The refusal of a call the limits leave out: open to neither, or not among what was given.</summary>
    private Exception RefusalOf(TokenAbility? needed) => (needed, IsAConnectedAgent()) switch
    {
        (null, true) => new AgentNotAcceptedException(),
        (null, false) => new PersonalTokenNotAcceptedException(),
        (TokenAbility.Administration, true) => new AgentMayNotAdministerException(),
        (_, true) => new AgentMayNotProposeException(),
        ({ } ability, false) => new TokenPermissionMissingException(ability),
    };

    /// <summary>All an identity is for the roles: its groups, and its address when its issuer says it verified it: one it leaves unsaid opens no team space.</summary>
    internal static IReadOnlyList<RoleHolder> HoldersOf(ClaimsPrincipal user) =>
        [.. user.FindAll(GroupsClaim).Select(claim => GroupName.Named(claim.Value)).OfType<RoleHolder>(), .. VerifiedAddress(user)];

    /// <summary>The address of an identity whose issuer says it verified it; none otherwise, one it leaves unsaid included.</summary>
    internal static IEnumerable<PersonEmail> VerifiedAddress(ClaimsPrincipal user) =>
        bool.TryParse(user.FindFirst(EmailVerifiedClaim)?.Value, out var verified) && verified
        && PersonEmail.Named(user.FindFirst(EmailClaim)?.Value) is { } address ? [address] : [];

    private List<TeamSpaceId> WithoutAdministrators(IEnumerable<TeamSpaceId> spaces) => [.. spaces.Where(space => space.Value != administrators.Group)];

    private IEnumerable<string> Groups() => currentUser().FindAll(GroupsClaim).Select(claim => claim.Value);
}
