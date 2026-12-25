using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The permissions of a personal token as the entry point writes them (A6.1).</summary>
public static class PersonalTokenPermissions
{
    private static readonly Dictionary<string, TokenAbility> Named = new(StringComparer.Ordinal)
    {
        ["reading"] = TokenAbility.Reading,
        ["generation"] = TokenAbility.Generation,
        ["proposal"] = TokenAbility.Proposal,
    };

    /// <summary>The permission this text names; none when it names none.</summary>
    public static TokenAbility? Read(string? text) => text is not null && Named.TryGetValue(text, out var permission) ? permission : null;

    public static string TextOf(TokenAbility permission) => Named.Single(one => one.Value == permission).Key;
}
