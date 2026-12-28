using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client in a language of packages (FR-410): the package is named by the words of the name of the API, after
/// <c>api</c> when the language could not import it otherwise, a name that starts with a digit or that is reserved. Several APIs
/// may thus give the same package (« Acme Payments », « acme-payments »): the file of the contract, which the lock names, holds
/// the name of the API itself, so that the client of one is never taken for that of the other
/// (<see cref="ClientLock.RequireHeldBy"/>).
/// </summary>
internal abstract record PackageClientNaming : ClientNaming
{
    /// <summary>The words of the language, and those Kiota reserves with them, separated by a space: Kiota would name such a package otherwise.</summary>
    protected abstract string Reserved { get; }

    public sealed override string SpaceOf(IReadOnlyList<string> words) => Joined(Importable(words));

    public sealed override string ClassOf(IReadOnlyList<string> words) => string.Concat(Importable(words).Select(Capitalised)) + "Client";

    public sealed override string ContractOf(ApiName api, IReadOnlyList<string> words) => Uri.EscapeDataString(api.Value);

    /// <summary>The name of the package, from its words in lower case.</summary>
    protected abstract string Joined(IReadOnlyList<string> words);

    /// <summary>The words of the package, which the language can import.</summary>
    private List<string> Importable(IReadOnlyList<string> words)
    {
        var lower = words.Select(word => word.ToLowerInvariant()).ToList();
        return char.IsAsciiDigit(lower[0][0]) || IsReserved(Joined(lower)) ? ["api", .. lower] : lower;
    }

    private bool IsReserved(string package) => Reserved.Split(' ').Contains(package, StringComparer.OrdinalIgnoreCase);
}
