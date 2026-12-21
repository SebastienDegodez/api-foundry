namespace Foundry.Domain.Catalogue;

/// <summary>
/// The administrator of a partner company (FR-603), named by the e-mail address of their identity when the company is
/// declared (<c>marc.roy@lumenbank.example</c>): the person the federated issuer of the company says to carry that address,
/// whatever its case.
/// </summary>
public sealed record PartnerAdministrator
{
    private PartnerAdministrator(string email)
    {
        Email = email;
    }

    public string Email { get; }

    /// <summary>The administrator of this e-mail address; refused with <see cref="PartnerAdministratorUnreadableException"/> when it is no address.</summary>
    public static PartnerAdministrator Of(string? email) =>
        email?.Trim() is { } address && IsEmail(address) ? new PartnerAdministrator(address) : throw new PartnerAdministratorUnreadableException();

    /// <summary>Whether this address is theirs, whatever its case.</summary>
    public bool Is(string? email) => string.Equals(Email, email, StringComparison.OrdinalIgnoreCase);

    /// <summary>One « @ » between two parts, without a space.</summary>
    private static bool IsEmail(string address) =>
        address.Split('@') is [{ Length: > 0 }, { Length: > 0 }] && !address.Any(char.IsWhiteSpace);
}
