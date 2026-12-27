namespace Foundry.Domain.ContractScores;

/// <summary>A server a contract declares: its address, each variable replaced by its default value (one without default stays, in braces), and whether the contract says what it is for.</summary>
public sealed record ServerAddress(string Url, bool Described) : IPlaced
{
    public ContractPlace Place => new(Url);

    private const string Encrypted = "https://";

    private static readonly string[] Schemes = [Encrypted, "http://"];

    private static readonly string[] Local = ["localhost", "127.0.0.1", "[::1]"];

    /// <summary>Whether one can call it as it is written.</summary>
    internal bool IsComplete() =>
        Schemes.Any(scheme => Url.StartsWith(scheme, StringComparison.OrdinalIgnoreCase) && Url.Length > scheme.Length)
        && !Url.Contains('{', StringComparison.Ordinal);

    /// <summary>Whether no call crosses the network in clear: it is encrypted, or on the machine of the caller.</summary>
    internal bool IsProtected() =>
        Url.StartsWith(Encrypted, StringComparison.OrdinalIgnoreCase)
        || (Uri.TryCreate(Url, UriKind.Absolute, out var server) && Local.Contains(server.Host, StringComparer.OrdinalIgnoreCase));
}

/// <summary>The servers a contract declares.</summary>
public sealed record ServerAddresses(IReadOnlyList<ServerAddress> All)
{
    /// <summary>What OpenAPI reads in a contract without server: the address the contract itself was read at, which nobody knows any more.</summary>
    private static readonly ServerAddress Undeclared = new("/", Described: false);

    /// <summary>Those one can call as they are written; a contract without server has one that cannot be.</summary>
    internal Judgement Complete() => Judgement.Of(All.Count == 0 ? [Undeclared] : All, address => address.IsComplete());

    /// <summary>The complete ones no call crosses in clear.</summary>
    internal Judgement Protected() => Judgement.Of([.. All.Where(address => address.IsComplete())], address => address.IsProtected());

    /// <summary>Those the contract says the use of: a test one is not taken for the real one.</summary>
    internal Judgement Described() => Judgement.Of(All, address => address.Described);
}
