namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// How a language names and places the SDK of an API in its own repository (EP-007): one layout per language Foundry holds SDK
/// repositories in (<see cref="ClientLanguage.OfSdk"/>). The contract, the changelog and the manifest are at the same place in each.
/// </summary>
internal abstract record SdkLayout
{
    private static readonly Dictionary<ClientLanguage, Func<SdkLayout>> Layouts = new()
    {
        [ClientLanguage.CSharp] = () => new DotNetSdkLayout(),
        [ClientLanguage.Java] = () => new JavaSdkLayout(),
        [ClientLanguage.Python] = () => new PythonSdkLayout(),
    };

    /// <summary>The languages with a layout, in the order the portal shows them.</summary>
    public static IReadOnlyList<ClientLanguage> Languages { get; } = [.. ClientLanguage.Delivered.Where(Layouts.ContainsKey)];

    /// <summary>The layout of this language; a language without one is refused, never laid out as another.</summary>
    public static SdkLayout Of(ClientLanguage language) => Layouts[language]();

    /// <summary>The name of the project, that of the folder or of the package of its code.</summary>
    public abstract string NameOf(ClientName client);

    /// <summary>The folder of the code of this project, from the root of the repository.</summary>
    public virtual string FolderOf(string project) => "src/" + project;

    /// <summary>The namespace Kiota is given for the code of this project.</summary>
    public abstract string NamespaceOf(string project);

    /// <summary>The file that states the version of this project, whose folder is given.</summary>
    public abstract string FileOf(string project, string folder);

    /// <summary>The name of the folder Kiota writes in that of the project.</summary>
    public abstract string Generated { get; }

    /// <summary>The name of the folder of the team's own code in that of the project.</summary>
    public abstract string Custom { get; }

    /// <summary>The folder of the tests of this project.</summary>
    public abstract string TestsOf(string project);
}
