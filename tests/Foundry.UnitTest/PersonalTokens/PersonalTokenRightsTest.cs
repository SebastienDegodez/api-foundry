using System.Security.Claims;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.PersonalTokens;

/// <summary>
/// What a call made with a personal token may do (A6.1): the rights the person has now, in the one team space of the token, within its
/// permission; it manages that space with the administration alone, and never the instance, whatever their groups.
/// </summary>
public sealed class PersonalTokenRightsTest
{
    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly TeamSpaceId Paiements = new("paiements");
    private static readonly ApiName Cart = new("cart-api");

    [Theory]
    [InlineData(SpaceRole.Reader, TokenAbility.Reading, false)]
    [InlineData(SpaceRole.Reader, TokenAbility.Proposal, false)]
    [InlineData(SpaceRole.Contributor, TokenAbility.Reading, false)]
    [InlineData(SpaceRole.Contributor, TokenAbility.Generation, true)]
    [InlineData(SpaceRole.Administrator, TokenAbility.Reading, false)]
    [InlineData(SpaceRole.Administrator, TokenAbility.Proposal, true)]
    public void A_token_changes_its_space_when_the_role_and_the_permission_both_allow_it_and_never_manages_it_without_the_administration(SpaceRole role, TokenAbility permission, bool changes)
    {
        var rights = RightsOf(permission, [Decided(role)], "paiements", "foundry-admins");

        Assert.Equal([Checkout], rights.TeamSpaces());
        Assert.Equal(changes ? [Checkout] : [], rights.ChangeableTeamSpaces());
        Assert.Equal(changes ? [Checkout] : [], rights.ChangeableTeamSpaces(Cart));
        Assert.Empty(rights.AdministeredTeamSpaces());
        Assert.Empty(rights.ManageableTeamSpaces(Cart));
        Assert.False(rights.AdministersTheInstance());
        Assert.Throws<NotAnAdministratorException>(rights.RequireAdministrator);
        Assert.Throws<NotATeamSpaceMemberException>(() => rights.RequireTeamMember(Paiements));
        Assert.Throws<NotATeamSpaceMemberException>(() => rights.RequireChange(Paiements, Cart));
    }

    [Theory]
    [InlineData(SpaceRole.Reader, false, false)]
    [InlineData(SpaceRole.Contributor, true, false)]
    [InlineData(SpaceRole.Administrator, true, true)]
    public void A_token_that_administers_does_what_the_role_of_its_person_allows_in_its_space_and_never_administers_the_instance(SpaceRole role, bool changes, bool manages)
    {
        var rights = RightsOf(TokenAbility.Administration, [Decided(role)], "paiements", "foundry-admins");

        Assert.Equal([Checkout], rights.TeamSpaces());
        Assert.Equal(changes ? [Checkout] : [], rights.ChangeableTeamSpaces());
        Assert.Equal(manages ? [Checkout] : [], rights.AdministeredTeamSpaces());
        Assert.Equal(manages ? [Checkout] : [], rights.ManageableTeamSpaces(Cart));
        Assert.False(rights.AdministersTheInstance());
    }

    [Theory]
    [InlineData(TokenAbility.Reading, false)]
    [InlineData(TokenAbility.Generation, true)]
    [InlineData(TokenAbility.Administration, true)]
    public void A_right_on_a_single_API_is_bounded_too(TokenAbility permission, bool changes)
    {
        Domain.Access.ApiRights[] given = [Given(Checkout, ApiRight.Manage), Given(Paiements, ApiRight.Manage)];

        var rights = RightsOf(permission, [Decided(SpaceRole.Reader)], given, "paiements");

        Assert.Equal(changes ? [Checkout] : [], rights.ChangeableTeamSpaces(Cart));
        Assert.Equal(changes ? [Cart] : [], rights.ApisGivenToChange(Checkout));
        Assert.Empty(rights.ApisGivenToChange(Paiements));
        Assert.Empty(rights.ManageableTeamSpaces(Cart));
    }

    [Fact]
    public void A_right_to_read_a_single_API_never_becomes_one_to_change_it() =>
        Assert.Empty(RightsOf(TokenAbility.Proposal, [Decided(SpaceRole.Reader)], [Given(Checkout, ApiRight.Read)]).ApisGivenToChange(Checkout));

    public static TheoryData<TokenAbility, TokenAbility, bool> Nested => new()
    {
        { TokenAbility.Reading, TokenAbility.Reading, true },
        { TokenAbility.Reading, TokenAbility.Generation, false },
        { TokenAbility.Reading, TokenAbility.Proposal, false },
        { TokenAbility.Generation, TokenAbility.Reading, true },
        { TokenAbility.Generation, TokenAbility.Generation, true },
        { TokenAbility.Generation, TokenAbility.Proposal, false },
        { TokenAbility.Proposal, TokenAbility.Reading, true },
        { TokenAbility.Proposal, TokenAbility.Generation, true },
        { TokenAbility.Proposal, TokenAbility.Proposal, true },
        { TokenAbility.Proposal, TokenAbility.Administration, false },
        { TokenAbility.Administration, TokenAbility.Proposal, true },
        { TokenAbility.Administration, TokenAbility.Administration, true },
    };

    [Theory]
    [MemberData(nameof(Nested))]
    public void Each_permission_holds_the_ones_before_it(TokenAbility permission, TokenAbility needed, bool holds)
    {
        var rights = RightsOf(permission, [Decided(SpaceRole.Contributor)]);

        var refusal = Record.Exception(() => rights.RequireTokenPermission(needed));

        Assert.Equal(holds ? null : "TokenMayNot" + needed switch
        {
            TokenAbility.Administration => "Administer",
            TokenAbility.Proposal => "Propose",
            _ => "Generate",
        }, refusal?.Message);
    }

    [Fact]
    public void A_call_open_to_no_token_refuses_the_strongest_one_and_leaves_everyone_else_alone()
    {
        Assert.Throws<PersonalTokenNotAcceptedException>(() => RightsOf(TokenAbility.Administration, [Decided(SpaceRole.Administrator)]).RequireTokenPermission(null));

        Of(new ClaimsPrincipal(new ClaimsIdentity([new("groups", "checkout")], "Bearer")), []).RequireTokenPermission(null);
    }

    [Fact]
    public void A_token_whose_person_has_no_role_left_is_refused_before_its_permission_is_looked_at() =>
        Assert.Throws<PersonalTokenRefusedException>(() => RightsOf(TokenAbility.Reading, [], "paiements").RequireTokenPermission(null));

    [Fact]
    public void The_claims_of_another_identity_never_limit_nor_open_anything()
    {
        ClaimsPrincipal forged = new(new ClaimsIdentity([new("groups", "paiements"), new("foundry_token_space", "checkout"), new("foundry_token_permission", "3")], "Bearer"));

        Assert.Equal([Paiements], Of(forged, []).TeamSpaces());
    }

    [Fact]
    public void An_identity_of_a_token_mixed_with_another_one_opens_nothing()
    {
        var person = Identity(TokenAbility.Proposal, "checkout");
        person.AddIdentity(new ClaimsIdentity([new("groups", "paiements")], "Bearer"));

        Assert.Throws<PersonalTokenRefusedException>(() => Of(person, []).TeamSpaces());
    }

    [Theory]
    [InlineData(null, "2")]
    [InlineData("not a space", "2")]
    [InlineData("checkout", null)]
    [InlineData("checkout", "0")]
    [InlineData("checkout", "9")]
    public void An_identity_of_a_token_without_limits_that_read_opens_nothing(string? space, string? permission)
    {
        Claim[] limits = [.. space is null ? [] : new[] { new Claim("foundry_token_space", space) }, .. permission is null ? [] : new[] { new Claim("foundry_token_permission", permission) }];

        Assert.Throws<PersonalTokenRefusedException>(() => Of(new ClaimsPrincipal(new ClaimsIdentity([new("groups", "checkout"), .. limits], PersonalTokenIdentity.Type)), []).TeamSpaces());
    }

    [Fact]
    public void Someone_who_became_a_partner_since_has_no_right_left_with_their_token()
    {
        var person = Identity(TokenAbility.Proposal, "checkout");
        ClaimsUserAuthorization rights = new(() => person, "foundry-admins", () => PartnersOf.Federated(new PartnerCompany(new PartnerCompanyId("lumen-bank"), "Lumen Bank"), "https://id.acme.example"), () => InstanceRights.Undecided);

        Assert.Empty(rights.TeamSpaces());
        Assert.Throws<NotAnInternalUserException>(rights.RequireInternalUser);
    }

    [Fact]
    public void The_person_is_read_with_the_groups_and_the_verified_address_their_rights_come_from()
    {
        var reading = SignedIn(new("sub", "7f3c"), new("iss", "https://id.acme.example"), new("groups", "checkout"), new("email", "karim@acme.example"), new("email_verified", "true")).Read();

        Assert.Equal(new PersonId("https://id.acme.example", "7f3c"), reading!.Person.Id);
        Assert.Equal("karim", reading.Person.Standing.Login);
        Assert.Equal([GroupName.Named("checkout")!, PersonEmail.Named("karim@acme.example")!], reading.Person.Standing.Holders);
    }

    [Fact]
    public void An_address_nobody_verified_an_agent_and_an_identity_without_identifier_give_no_token()
    {
        Assert.Empty(SignedIn(Issuer, new("sub", "7f3c"), new("email", "karim@acme.example")).Read()!.Person.Standing.Holders);
        Assert.Null(SignedIn(Issuer, new Claim("sub", "7f3c"), new Claim("foundry_space", "checkout")).Read());
        Assert.Null(SignedIn(Issuer, new Claim("groups", "checkout")).Read());
        Assert.Null(SignedIn(new Claim("sub", "7f3c")).Read());
        Assert.Null(new PersonSignedIn(() => Identity(TokenAbility.Proposal, "checkout"), () => Now, SignedInUser.MemberOf(), new PassTime { Now = Now }).Read());
        Assert.Null(new PersonSignedIn(() => Person(Issuer, new Claim("sub", "7f3c")), () => null, SignedInUser.MemberOf(), new PassTime { Now = Now }).Read());
        Assert.Null(new PersonSignedIn(() => Person(Issuer, new Claim("sub", "7f3c")), () => Now, new PartnerUser(null), new PassTime { Now = Now }).Read());
    }

    [Fact]
    public void A_reading_dated_by_a_clock_ahead_is_of_now() =>
        Assert.Equal(Now, new PersonSignedIn(() => Person(Issuer, new Claim("sub", "7f3c")), () => Now.AddDays(2), SignedInUser.MemberOf(), new PassTime { Now = Now }).Read()!.ReadAt);

    private static readonly Claim Issuer = new("iss", "https://id.acme.example");
    private static readonly DateTimeOffset Now = new(2027, 1, 12, 9, 0, 0, TimeSpan.Zero);

    private static PersonSignedIn SignedIn(params Claim[] claims) => new(() => Person(claims), () => Now, SignedInUser.MemberOf(), new PassTime { Now = Now });

    private static ClaimsPrincipal Person(params Claim[] claims) => new(new ClaimsIdentity([.. claims, new("preferred_username", "karim")], "test", "preferred_username", "groups"));

    private static Domain.Access.SpaceRoles Decided(SpaceRole role) =>
        Domain.Access.SpaceRoles.Of(Checkout, [new RoleDecision(new RoleChange(PersonEmail.Named("karim@acme.example")!, new RoleReplacement(null, role)), new RoleTrace("Nadia", Now))]);

    private static Domain.Access.ApiRights Given(TeamSpaceId space, ApiRight right) =>
        Domain.Access.ApiRights.Of(space, [new ApiRightDecision(new ApiRightChange(new HeldApi(PersonEmail.Named("karim@acme.example")!, Cart), new ApiRightReplacement(null, right)), new RoleTrace("Nadia", Now))]);

    private static ClaimsPrincipal Identity(TokenAbility permission, params string[] groups) => PersonalTokenIdentity.Of(
        new TokenBearer(
            new IdentifiedPerson(new PersonId("https://id.acme.example", "7f3c"), new PersonStanding("karim", [.. groups.Select(GroupName.Named).OfType<RoleHolder>(), PersonEmail.Named("karim@acme.example")!])),
            new TokenScope(Checkout, permission)), "preferred_username");

    private static ClaimsUserAuthorization RightsOf(TokenAbility permission, IReadOnlyList<Domain.Access.SpaceRoles> roles, params string[] groups) => RightsOf(permission, roles, [], groups);

    private static ClaimsUserAuthorization RightsOf(TokenAbility permission, IReadOnlyList<Domain.Access.SpaceRoles> roles, IReadOnlyList<Domain.Access.ApiRights> given, params string[] groups) =>
        Of(Identity(permission, groups), roles, given);

    private static ClaimsUserAuthorization Of(ClaimsPrincipal person, IReadOnlyList<Domain.Access.SpaceRoles> roles, IReadOnlyList<Domain.Access.ApiRights>? given = null) =>
        new(() => person, "foundry-admins", () => PartnerCompanies.None, () => InstanceRights.Of(InstanceRoles.Of(roles), given ?? []));
}
