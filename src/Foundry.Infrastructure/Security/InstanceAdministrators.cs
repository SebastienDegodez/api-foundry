using System.Security.Claims;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The first administrators of the instance, given by its configuration and by nothing else (PRD-access A2.1): the members of a group of
/// the identity provider (<c>foundry.admin.group</c>, <c>foundry-admins</c> by default), and the people named by their e-mail address
/// (<c>foundry.admin.emails</c>, separated by commas, nobody by default). An address counts only when the provider says it verified it: one
/// it leaves unsaid names nobody. Whose identity it is, a partner's or a personal token's, is told before (<see cref="ClaimsUserAuthorization"/>).
/// </summary>
internal sealed class InstanceAdministrators(string group, IReadOnlyCollection<PersonEmail> people)
{
    /// <summary>The setting naming the group of the administrators.</summary>
    internal const string GroupSetting = "foundry.admin.group";

    /// <summary>The setting naming administrators by their e-mail address.</summary>
    internal const string EmailsSetting = "foundry.admin.emails";

    private const string DefaultGroup = "foundry-admins";

    /// <summary>What another separator or a pasted address leaves: such a value would start Foundry and name nobody.</summary>
    private const string NeverInAnAddress = ";<>\"";

    /// <summary>The group of the administrators, which never names a team space.</summary>
    internal string Group => group;

    /// <summary>Whether the provider says this user is one of them.</summary>
    internal bool Include(ClaimsPrincipal user) =>
        user.FindAll(ClaimsUserAuthorization.GroupsClaim).Any(claim => claim.Value == group)
        || ClaimsUserAuthorization.VerifiedAddress(user).Any(people.Contains);

    /// <summary>Those the instance names.</summary>
    /// <exception cref="ArgumentException">A value is no e-mail address: it stops the start, naming the setting and the value.</exception>
    internal static InstanceAdministrators Of(IConfiguration configuration) => new(
        FoundrySettings.Text(configuration, GroupSetting) is { Length: > 0 } named ? named : DefaultGroup,
        [.. (FoundrySettings.Text(configuration, EmailsSetting) ?? string.Empty)
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(AddressOf)]);

    private static PersonEmail AddressOf(string written) => (written.Any(NeverInAnAddress.Contains) ? null : PersonEmail.Named(written))
        ?? throw new ArgumentException($"{EmailsSetting} names {written}, which is no e-mail address: write addresses separated by commas");
}
