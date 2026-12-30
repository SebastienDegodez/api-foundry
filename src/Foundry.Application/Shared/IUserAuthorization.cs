using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>
/// The rights of the user the use case runs for, as their identity states them (the groups of their token): the team spaces
/// they belong to and whether they administer the instance. A use case checks them itself; the entry points (an API route
/// filter) may refuse earlier with the same port, never instead of it (src/AGENTS.md section 11). A right that depends on
/// data Foundry keeps (the team that owns an API, the repositories bound to a team) is a decision of the domain, not of this
/// port. The implementation reads the identity in Infrastructure: a use case never sees a token nor a claim.
/// </summary>
public interface IUserAuthorization
{
    /// <summary>
    /// The team spaces the user belongs to, each once: those where one of their groups has a role, a reader's included (A2.2); never the administrators' group, and none for an identity issued for a
    /// partner company, whatever groups it carries (FR-603).
    /// </summary>
    IReadOnlyList<TeamSpaceId> TeamSpaces();

    /// <summary>The team spaces the user may change, each once: those of <see cref="TeamSpaces"/> where they are more than a reader (A2.2).</summary>
    IReadOnlyList<TeamSpaceId> ChangeableTeamSpaces();

    /// <summary>
    /// The team spaces for which the user may change what is about this API, each once (the right « API: Modify », A2.2): those of
    /// <see cref="ChangeableTeamSpaces()"/>, and those they only read where they were given this very API. As
    /// <see cref="ManageableTeamSpaces"/>, it does not say that the space owns the API.
    /// </summary>
    IReadOnlyList<TeamSpaceId> ChangeableTeamSpaces(ApiName api);

    /// <summary>
    /// The single APIs the user was given to change in this team space, by name (A2.2): what a reader of it may still change. It
    /// does not say that the space owns them, and it checks nothing: <see cref="RequireChange(TeamSpaceId, ApiName)"/> does.
    /// </summary>
    IReadOnlyList<ApiName> ApisGivenToChange(TeamSpaceId teamSpaceId);

    /// <summary>
    /// The team spaces for which the user manages this API, each once (the right « API: Manage », A2.2): those of
    /// <see cref="TeamSpaces"/> they administer, and those where they were given the right on this very API. It does not say that
    /// the space owns the API: the use case looks for the owner among them. Administering the instance does not give it, and an agent has none.
    /// </summary>
    IReadOnlyList<TeamSpaceId> ManageableTeamSpaces(ApiName api);

    /// <summary>
    /// The team spaces the user administers, each once: those of <see cref="TeamSpaces"/> where their role is administrator (A2.2).
    /// Administering the instance does not give it, and an agent has none.
    /// </summary>
    IReadOnlyList<TeamSpaceId> AdministeredTeamSpaces();

    /// <summary>Whether the user administers the instance, never an agent they connected; a use case reserved to them asks <see cref="RequireAdministrator"/>.</summary>
    bool AdministersTheInstance();

    /// <summary>
    /// The team space the person consented an agent for, when the identity is an agent's (FR-205): none when the identity
    /// names none, or names no team space.
    /// </summary>
    TeamSpaceId? ConsentedTeamSpace();

    /// <summary>Refuses, with <see cref="NotATeamSpaceMemberException"/>, a user who does not belong to <paramref name="teamSpaceId"/>.</summary>
    void RequireTeamMember(TeamSpaceId teamSpaceId);

    /// <summary>
    /// Refuses a user who may not change <paramref name="teamSpaceId"/> as a whole (the right « API: Modify » of a role, A2.2): with
    /// <see cref="NotATeamSpaceMemberException"/> when they do not belong to it, with <see cref="ReaderMayNotChangeException"/>
    /// when they only read it.
    /// </summary>
    void RequireChange(TeamSpaceId teamSpaceId);

    /// <summary>
    /// Refuses, as <see cref="RequireChange(TeamSpaceId)"/>, a user who may not change what the team space holds about this API: one
    /// who only reads the team space may, when they were given this very API.
    /// </summary>
    void RequireChange(TeamSpaceId teamSpaceId, ApiName api);

    /// <summary>
    /// Refuses a call made with a personal token (A6.1) that its limits do not allow: with <see cref="PersonalTokenRefusedException"/> when
    /// its person has no role left in its team space, with <see cref="PersonalTokenNotAcceptedException"/> when <paramref name="needed"/> is
    /// none, the call being open to no token, with <see cref="TokenPermissionMissingException"/> when it has not that permission. Never
    /// refuses a person who signed in. Every other answer of this port is already bounded by the limits of the token.
    /// </summary>
    void RequireTokenPermission(TokenAbility? needed);

    /// <summary>
    /// Refuses, with <see cref="AgentMayNotAdministerException"/>, an agent that reads or changes the administration of what its person did not give it (A6.8): this API, or the
    /// roles of its space when <paramref name="api"/> is none. Never refuses anyone else.
    /// </summary>
    void RequireGivenToAdminister(ApiName? api);

    /// <summary>
    /// Refuses whoever may not decide on a proposal nor open a pull request for the person (A6.8), whatever the rights of that person: an agent, or another program
    /// that calls with their token, with <see cref="ReviewNeedsAPersonException"/>; a personal token without the permission « Proposition », as
    /// <see cref="RequireTokenPermission"/>. It says nothing of the API the decision is about: <see cref="RequireChange(TeamSpaceId, ApiName)"/> does.
    /// </summary>
    void RequireReviewer();

    /// <summary>Refuses, with <see cref="NotAnAdministratorException"/>, a user who does not administer the instance.</summary>
    void RequireAdministrator();

    /// <summary>
    /// The partner company the user belongs to (FR-603): the company whose federated issuer issued their identity, when it
    /// names the company in its groups (<c>partner:&lt;company&gt;</c>) or is that of the administrator declared for it; none
    /// for an internal identity.
    /// </summary>
    PartnerCompanyId? PartnerCompany();

    /// <summary>
    /// Whether the user is the administrator declared for their partner company (FR-603): the issuer of the company issued
    /// their identity, with the e-mail address declared. Never a right on the instance.
    /// </summary>
    bool AdministersPartnerCompany();

    /// <summary>
    /// Refuses, with <see cref="NotAnInternalUserException"/>, an identity issued for a partner company: it is never taken
    /// for a member of an internal team (FR-603, NFR-07).
    /// </summary>
    void RequireInternalUser();
}
