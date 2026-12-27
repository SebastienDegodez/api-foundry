namespace Foundry.Domain.ContractScores;

/// <summary>The addresses of the servers a contract declares, their variables replaced by their default value.</summary>
public sealed record ServerAddresses(IReadOnlyList<string> All)
{
    /// <summary>What OpenAPI reads in a contract without server: the address the contract itself was read at, which nobody knows any more.</summary>
    private const string Undeclared = "/";

    private static readonly string[] Schemes = ["https://", "http://"];

    /// <summary>Those one can call as they are written; a contract without server has one that cannot be.</summary>
    internal Share Complete() => Share.Of(All.Count == 0 ? [Undeclared] : All, IsComplete);

    private static bool IsComplete(string address) =>
        Schemes.Any(scheme => address.StartsWith(scheme, StringComparison.OrdinalIgnoreCase) && address.Length > scheme.Length);
}
