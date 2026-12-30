namespace Foundry.Domain.Catalogue;

/// <summary>
/// The address at which Microcks answers gRPC (FR-105), on a port of its own that it tells nobody: the administrator of Foundry gives it. The
/// host and the port, as every gRPC client takes them (<c>microcks.acme.internal:9090</c>), and whether the calls are encrypted.
/// </summary>
public sealed record GrpcMockAddress
{
    private GrpcMockAddress(string value, bool encrypted)
    {
        Value = value;
        IsEncrypted = encrypted;
    }

    /// <summary>The host and the port.</summary>
    public string Value { get; }

    /// <summary>Whether it answers in TLS alone.</summary>
    public bool IsEncrypted { get; }

    /// <summary>
    /// The address written as an http address, or an https one for TLS; none when it is not such an address of a host alone: no user, no path,
    /// no query string, no fragment, which a gRPC client would not send.
    /// </summary>
    public static GrpcMockAddress? Given(string? written) =>
        Uri.TryCreate(written, UriKind.Absolute, out var address) && address is { Scheme: "http" or "https", UserInfo: "", PathAndQuery: "/", Fragment: "" }
            ? new($"{address.Host}:{address.Port}", address.Scheme == "https")
            : null;
}
