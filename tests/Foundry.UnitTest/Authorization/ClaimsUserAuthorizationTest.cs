using System.Security.Claims;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.UnitTest.Authorization;

/// <summary>
/// The user's rights read from the <c>groups</c> claim of their identity, as <see cref="UserAuthorizationModule"/> composes
/// them: the team spaces are the groups that name one, never the administrators' group; that group alone administers.
/// </summary>
public sealed class ClaimsUserAuthorizationTest
{
    [Fact]
    public void The_team_spaces_are_the_groups_naming_one_each_once_never_the_administrators_group() =>
        Assert.Equal([new TeamSpaceId("payments-team"), new TeamSpaceId("claims-team")],
            Of("payments-team", "Not A Space", "foundry-admins", "claims-team", "payments-team").TeamSpaces());

    [Fact]
    public void A_member_of_the_team_space_is_admitted() =>
        Of("payments-team").RequireTeamMember(new TeamSpaceId("payments-team"));

    [Fact]
    public void A_user_outside_the_team_space_is_refused_naming_it() =>
        Assert.Equal("claims-team", Assert.Throws<NotATeamSpaceMemberException>(() =>
            Of("payments-team").RequireTeamMember(new TeamSpaceId("claims-team"))).TeamSpace);

    [Fact]
    public void The_administrators_group_is_no_team_space_to_be_a_member_of() =>
        Assert.Throws<NotATeamSpaceMemberException>(() => Of("foundry-admins").RequireTeamMember(new TeamSpaceId("foundry-admins")));

    [Fact]
    public void A_member_of_the_administrators_group_administers_the_instance() =>
        Of("foundry-admins").RequireAdministrator();

    [Fact]
    public void A_user_outside_the_administrators_group_is_refused() =>
        Assert.Throws<NotAnAdministratorException>(() => Of("payments-team").RequireAdministrator());

    [Fact]
    public void The_setting_names_the_administrators_group()
    {
        var platform = Of(new Dictionary<string, string?> { ["FOUNDRY_ADMIN_GROUP"] = "platform" }, "platform", "foundry-admins");

        platform.RequireAdministrator();
        Assert.Equal([new TeamSpaceId("foundry-admins")], platform.TeamSpaces());
    }

    private static IUserAuthorization Of(params string[] groups) => Of(new Dictionary<string, string?>(), groups);

    private static IUserAuthorization Of(Dictionary<string, string?> settings, params string[] groups)
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity([.. groups.Select(group => new Claim(ClaimsUserAuthorization.GroupsClaim, group))], "test"));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new ServiceCollection().AddUserAuthorizationModule(configuration, _ => user).BuildServiceProvider().GetRequiredService<IUserAuthorization>();
    }
}
