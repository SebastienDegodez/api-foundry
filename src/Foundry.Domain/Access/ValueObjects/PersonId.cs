using System.Security.Cryptography;
using System.Text;

namespace Foundry.Domain.Access;

/// <summary>
/// Who a person is for Foundry whatever their name becomes (A1.2): the stable identifier their identity provider gives them, and that
/// provider when the identity names it. The same identifier given by another provider is another person.
/// </summary>
public sealed record PersonId(string? Issuer, string Subject)
{
    /// <summary>The two in one key of a fixed length, which tells neither.</summary>
    public string Key => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{Issuer?.Length ?? -1}:{Issuer}{Subject}")));
}
