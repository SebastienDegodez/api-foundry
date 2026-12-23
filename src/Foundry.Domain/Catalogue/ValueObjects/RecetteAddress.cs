namespace Foundry.Domain.Catalogue;

/// <summary>
/// The address of the recette of an API, as its owner team declares it on the page of the API (FR-502): the one place, beside
/// the mock, <c>foundry call</c> sends a request to, with the access secret of the person. An absolute https address of a path
/// alone: no user, no query string, no fragment, no character but the visible ones of ASCII (a name out of ASCII is written in
/// its <c>xn--</c> form, so that no letter passes for another). Foundry keeps it and never calls it.
/// </summary>
public sealed record RecetteAddress
{
    private const string Https = "https://";
    private const string NeverHeld = "?#\\";
    private const int Longest = 2000;

    private RecetteAddress(string value)
    {
        Value = value;
    }

    /// <summary>The address, its host in lower case and without a final slash.</summary>
    public string Value { get; }

    /// <summary>The address this text writes; refused with <see cref="RecetteAddressRefusedException"/>, which never repeats it, when it is none.</summary>
    public static RecetteAddress Of(string? written) => Served(written) ?? throw new RecetteAddressRefusedException();

    /// <summary>The address this text writes; none when it is not one a secret may be sent to.</summary>
    public static RecetteAddress? Served(string? written) =>
        written is not null && IsWrittenAsOne(written) && Uri.TryCreate(written, UriKind.Absolute, out var address) && address is { Scheme: "https", Host: not "" }
            ? new(address.AbsoluteUri.TrimEnd('/'))
            : null;

    private static bool IsWrittenAsOne(string written) =>
        written.Length <= Longest
        && written.StartsWith(Https, StringComparison.OrdinalIgnoreCase)
        && written.All(character => character is > ' ' and <= '~' && !NeverHeld.Contains(character, StringComparison.Ordinal))
        && !written[Https.Length..].Split('/')[0].Contains('@', StringComparison.Ordinal);
}
