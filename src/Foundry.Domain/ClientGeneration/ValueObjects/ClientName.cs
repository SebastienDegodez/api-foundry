using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The name of the typed client of an API in a language, derived from the name of the API (EP-004-S02 Q5), its runs of letters
/// and digits, as that language writes it (<see cref="ClientNaming"/>): « acme-payments » gives the namespace
/// <c>AcmePayments</c> in <c>src/Generated/AcmePayments</c> in .NET, the package <c>acme_payments</c> in
/// <c>src/generated/acme_payments</c> in Python, and the class <c>AcmePaymentsClient</c> in each. Each client has its own folder
/// and its own lock (Kiota's own defaults, ApiClient and ApiSdk, would be the same for every API).
/// </summary>
public sealed partial record ClientName
{
    private ClientName(ApiName api, ClientLanguage language)
    {
        Api = api;
        Language = language;
    }

    public ApiName Api { get; }

    public ClientLanguage Language { get; }

    /// <summary>The namespace of the client, or its package, as its folder names it: <c>AcmePayments</c>, <c>acme_payments</c>, <c>acmepayments</c>.</summary>
    public string Value => Naming.SpaceOf(Words(Api));

    /// <summary>The namespace Kiota is given: <c>AcmePayments</c>, <c>src.generated.acme_payments</c>, <c>generated.acmepayments</c>.</summary>
    public string Namespace => Naming.NamespaceOf(Value);

    /// <summary>
    /// The namespace Kiota is given in a project whose Go module is this one, if any; refused in Go without it, whose packages are
    /// imported by its path.
    /// </summary>
    public string NamespaceIn(GoModule? module) => Naming.NamespaceIn(module, Value);

    /// <summary>The class of the client: <c>AcmePaymentsClient</c>.</summary>
    public string ClassName => Naming.ClassOf(Words(Api));

    /// <summary>The folder of the clients of that language, relative to the root of the repository, with forward slashes.</summary>
    public string Root => Naming.Root;

    /// <summary>The folder of the client in the repository, relative to its root, with forward slashes.</summary>
    public string Folder => Root + "/" + Value;

    /// <summary>The lock Kiota writes beside the client, relative to the root of the repository (EP-004-S04).</summary>
    public string LockFile => Folder + "/kiota-lock.json";

    /// <summary>What the file of its contract names it by: <c>AcmePayments</c>, or the name of the API in every other language.</summary>
    public string Contract => Naming.ContractOf(Api, Words(Api));

    /// <summary>Whether the file of a contract named by this is that of an API whose client has the folder of this one.</summary>
    internal bool SharesItsFolderWith(string contract)
    {
        var api = new ApiName(Uri.UnescapeDataString(contract));
        return Words(api).Count > 0 && new ClientName(api, Language) is var other && other.Contract == contract && other.Folder == Folder;
    }

    private ClientNaming Naming => ClientNaming.Of(Language);

    /// <summary>The name of the .NET client of this API; refused when the name of the API holds no letter nor digit.</summary>
    public static ClientName Of(ApiName api) => Of(api, ClientLanguage.CSharp);

    /// <summary>The name of the client of this API in this language; refused when the name of the API holds no letter nor digit.</summary>
    public static ClientName Of(ApiName api, ClientLanguage language)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(language);
        return Words(api).Count == 0 ? throw new ClientNameUnderivableException(api) : new ClientName(api, language);
    }

    private static List<string> Words(ApiName api) => [.. Word().Matches(api.Value).Select(match => match.Value)];

    [GeneratedRegex("[A-Za-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex Word();
}
