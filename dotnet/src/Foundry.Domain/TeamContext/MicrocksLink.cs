namespace Foundry.Domain.TeamContext;

/// <summary>How a team space reaches its Microcks: an HTTP(S) address with a host, and a service account (E1.1).</summary>
public sealed record MicrocksLink
{
    private static readonly string[] Schemes = ["http", "https"];

    public MicrocksLink(Uri? address, ServiceAccount account)
    {
        Address = address is { IsAbsoluteUri: true, Host.Length: > 0 } && Schemes.Contains(address.Scheme)
            ? address
            : throw new MicrocksAddressInvalidException();
        Account = account;
    }

    public Uri Address { get; }

    public ServiceAccount Account { get; }

    public static MicrocksLink Of(string address, string account) => new(Parsed(address), new ServiceAccount(account));

    private static Uri Parsed(string address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var parsed) ? parsed : throw new MicrocksAddressInvalidException();
}
