using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// How a language names and places the client of an API (EP-004-S02 Q5), from the words of the name of the API, its runs of
/// letters and digits: one naming per language delivered.
/// </summary>
internal abstract record ClientNaming
{
    private static readonly Dictionary<ClientLanguage, Func<ClientNaming>> Namings = new()
    {
        [ClientLanguage.CSharp] = () => new DotNetClientNaming(),
        [ClientLanguage.Java] = () => new JavaClientNaming(),
        [ClientLanguage.Python] = () => new PythonClientNaming(),
        [ClientLanguage.TypeScript] = () => new TypeScriptClientNaming(),
        [ClientLanguage.Go] = () => new GoClientNaming(),
        [ClientLanguage.Php] = () => new PhpClientNaming(),
        [ClientLanguage.Ruby] = () => new RubyClientNaming(),
        [ClientLanguage.Dart] = () => new DartClientNaming(),
    };

    /// <summary>The naming of this language, built alone; a language without one is refused, never named as another.</summary>
    public static ClientNaming Of(ClientLanguage language) => Namings[language]();

    /// <summary>The folder of the clients of that language in the repository, relative to its root.</summary>
    public abstract string Root { get; }

    /// <summary>The namespace of the client, or its package: the name of its folder.</summary>
    public abstract string SpaceOf(IReadOnlyList<string> words);

    /// <summary>The namespace Kiota is given for the client of that name.</summary>
    public abstract string NamespaceOf(string space);

    /// <summary>The namespace Kiota is given in a project whose Go module is this one, if any: Go alone names its code by it.</summary>
    public virtual string NamespaceIn(GoModule? module, string space) => NamespaceOf(space);

    /// <summary>The name of its class.</summary>
    public abstract string ClassOf(IReadOnlyList<string> words);

    /// <summary>What the file of the contract handed to Kiota, and so the lock, names the client by.</summary>
    public abstract string ContractOf(ApiName api, IReadOnlyList<string> words);

    protected static string Capitalised(string word) => char.ToUpperInvariant(word[0]) + word[1..];
}
