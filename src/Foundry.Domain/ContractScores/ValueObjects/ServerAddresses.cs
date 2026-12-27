namespace Foundry.Domain.ContractScores;

/// <summary>The addresses of the servers a contract declares, each variable replaced by its default value; one without default stays, in braces.</summary>
public sealed record ServerAddresses(IReadOnlyList<string> All)
{
    /// <summary>What OpenAPI reads in a contract without server: the address the contract itself was read at, which nobody knows any more.</summary>
    private const string Undeclared = "/";

    private const string Encrypted = "https://";

    private static readonly string[] Schemes = [Encrypted, "http://"];

    private static readonly string[] Local = ["localhost", "127.0.0.1", "[::1]"];

    /// <summary>Those one can call as they are written; a contract without server has one that cannot be.</summary>
    internal Share Complete() => Share.Of(All.Count == 0 ? [Undeclared] : All, IsComplete);

    /// <summary>The complete ones no call crosses in clear: encrypted, or on the machine of the caller.</summary>
    internal Share Protected() => Share.Of([.. All.Where(IsComplete)], IsProtected);

    private static bool IsProtected(string address) =>
        address.StartsWith(Encrypted, StringComparison.OrdinalIgnoreCase)
        || (Uri.TryCreate(address, UriKind.Absolute, out var server) && Local.Contains(server.Host, StringComparer.OrdinalIgnoreCase));

    private static bool IsComplete(string address) =>
        Schemes.Any(scheme => address.StartsWith(scheme, StringComparison.OrdinalIgnoreCase) && address.Length > scheme.Length)
        && !address.Contains('{', StringComparison.Ordinal);
}
