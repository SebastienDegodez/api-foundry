using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The response headers an operation declares, by status as the contract writes it (<c>201</c>, <c>4XX</c>,
/// <c>default</c>), each name in lower case, as HTTP compares them (E2.9).
/// </summary>
public sealed class DeclaredHeaders
{
    private readonly Dictionary<string, HashSet<string>> byStatus;

    public DeclaredHeaders(IReadOnlyDictionary<string, IReadOnlyList<string>> byStatus)
    {
        this.byStatus = byStatus.ToDictionary(status => status.Key, status => status.Value.Select(Lowered).ToHashSet());
    }

    public static DeclaredHeaders None() => new(new Dictionary<string, IReadOnlyList<string>>());

    /// <summary>Whether the response of that declared status declares the header.</summary>
    internal bool Declares(string status, string name) =>
        byStatus.TryGetValue(status, out var declared) && declared.Contains(Lowered(name));

    private static string Lowered(string name) => PlainText.LowerCaseRoot(name);
}
