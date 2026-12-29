using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The permissions of a personal token as the entry point writes them (A6.1): <c>reading</c>, <c>generation</c>, <c>proposal</c>, <c>administration</c>.</summary>
public static class PersonalTokenPermissions
{
    /// <summary>The permission this text names; none when it names none.</summary>
    public static TokenAbility? Read(string? text) => Enum.GetValues<TokenAbility>().Cast<TokenAbility?>().FirstOrDefault(permission => TextOf(permission!.Value) == text);

    public static string TextOf(TokenAbility permission) => permission.ToString().ToLowerInvariant();
}
