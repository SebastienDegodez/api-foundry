using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// How a language names and places the client of an API (EP-004-S02 Q5), from the words of the name of the API, its runs of
/// letters and digits: one naming per language delivered.
/// </summary>
internal abstract record ClientNaming
{
    /// <summary>The naming of this language.</summary>
    public static ClientNaming Of(ClientLanguage language) => language == ClientLanguage.Python ? new PythonClientNaming() : new DotNetClientNaming();

    /// <summary>The folder of the clients of that language in the repository, relative to its root.</summary>
    public abstract string Root { get; }

    /// <summary>The namespace of the client, or its package.</summary>
    public abstract string SpaceOf(IReadOnlyList<string> words);

    /// <summary>The class of the client.</summary>
    public abstract string ClassOf(IReadOnlyList<string> words);

    /// <summary>What the file of the contract handed to Kiota, and so the lock, names the client by.</summary>
    public abstract string ContractOf(ApiName api, IReadOnlyList<string> words);

    protected static string Capitalised(string word) => char.ToUpperInvariant(word[0]) + word[1..];
}
