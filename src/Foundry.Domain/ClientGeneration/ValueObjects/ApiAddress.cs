namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The address of an API the code generated from its contract calls by itself (FR-401): the first server of the contract, when
/// it can be called as it is written. A relative server, one with a variable, or one that is not HTTP is no address: the
/// person gives it in their code.
/// </summary>
public sealed record ApiAddress
{
    private ApiAddress(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>The address this server gives; none when it gives none that can be called.</summary>
    public static ApiAddress? Of(string? server) => IsCallable(server) ? new ApiAddress(server!) : null;

    private static bool IsCallable(string? server) =>
        Uri.TryCreate(server, UriKind.Absolute, out var address)
        && (address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeHttp)
        && !server!.Contains('{', StringComparison.Ordinal);
}
