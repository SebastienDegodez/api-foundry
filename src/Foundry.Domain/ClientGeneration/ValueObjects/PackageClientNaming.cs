using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client in a language of packages (FR-410): the package is named by the words of the name of the API in lower case, after
/// <c>api</c> when the language could not import it otherwise, a name that starts with a digit or that is reserved. Several APIs
/// may thus give the same package (« Acme Payments », « acme-payments »): the file of the contract, which the lock names, holds
/// the name of the API itself, so that the client of one is never taken for that of the other
/// (<see cref="ClientLock.RequireHeldBy"/>).
/// </summary>
internal abstract record PackageClientNaming : ClientNaming
{
    /// <summary>What stands between two words in the name of a package.</summary>
    protected abstract string Separator { get; }

    /// <summary>The words of the language, in lower case, and those Kiota reserves with them, whose package it would name otherwise.</summary>
    protected abstract IReadOnlySet<string> Reserved { get; }

    public sealed override string SpaceOf(IReadOnlyList<string> words) => string.Join(Separator, Importable(words));

    public sealed override string ClassOf(IReadOnlyList<string> words) => string.Concat(Importable(words).Select(Capitalised)) + "Client";

    public sealed override string ContractOf(ApiName api, IReadOnlyList<string> words) => Uri.EscapeDataString(api.Value);

    /// <summary>The words of the package, which the language can import.</summary>
    private IEnumerable<string> Importable(IReadOnlyList<string> words)
    {
        var lower = words.Select(word => word.ToLowerInvariant()).ToList();
        return char.IsAsciiDigit(lower[0][0]) || Reserved.Contains(string.Join(Separator, lower)) ? lower.Prepend("api") : lower;
    }
}
