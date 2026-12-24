namespace Foundry.Domain.Access;

/// <summary>
/// A person as an administrator names them before they ever signed in (A2.3): their e-mail address, whatever its case. It
/// stands for a signed-in person only when the identity provider verified it.
/// </summary>
public sealed record PersonEmail : RoleHolder
{
    private const int LongestAddress = 254;

    private PersonEmail(string value)
        : base(value)
    {
    }

    /// <summary>The person this address names, without the spaces around it; none when it is no address.</summary>
    public static PersonEmail? Named(string? text) => IsAddress(text?.Trim()) ? new PersonEmail(text!.Trim().ToLowerInvariant()) : null;

    private static bool IsAddress(string? text) =>
        text is { Length: <= LongestAddress } && text.Split('@') is [{ Length: > 0 }, { Length: > 0 }]
        && !text.Any(character => char.IsWhiteSpace(character) || char.IsControl(character));
}
