namespace Foundry.Domain.Catalogue;

/// <summary>
/// The licence a contract gives its API (<c>info.license</c>, EP-006-S10): its name, and the address of its terms. Both are
/// written by whoever wrote the contract, and read by people of other companies: an address that is not an absolute https one, or
/// that holds a user, is no address.
/// </summary>
public sealed record ApiLicense
{
    private ApiLicense(string name, string? url)
    {
        Name = name;
        Url = url;
    }

    public string Name { get; }

    public string? Url { get; }

    /// <summary>The licence of this name and this address; none without a name.</summary>
    public static ApiLicense? Of(string? name, string? url) => string.IsNullOrWhiteSpace(name) ? null : new(name.Trim(), AddressOf(url));

    private static string? AddressOf(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var address) && address is { Scheme: "https", UserInfo: "" } ? address.AbsoluteUri : null;
}
