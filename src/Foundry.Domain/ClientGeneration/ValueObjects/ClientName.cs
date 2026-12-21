using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The name of the typed client of an API, derived from the name of the API (EP-004-S02 Q5): each run of letters and
/// digits starts with a capital and the rest is dropped (« acme-payments » gives « AcmePayments »), a name that would start
/// with a digit is prefixed with « Api ». It is the namespace of the client, its class is that name followed by « Client »
/// (« AcmePaymentsClient »), and it is written in the folder <c>src/Generated/&lt;name&gt;</c> of the person's repository,
/// so that two APIs never collide in one repository (Kiota's own defaults, ApiClient and ApiSdk, would).
/// </summary>
public sealed partial record ClientName
{
    /// <summary>The folder of the clients in the repository, relative to its root.</summary>
    public const string GeneratedFolder = "src/Generated";

    private ClientName(string value)
    {
        Value = value;
    }

    /// <summary>The namespace of the client: <c>AcmePayments</c>.</summary>
    public string Value { get; }

    /// <summary>The class of the client: <c>AcmePaymentsClient</c>.</summary>
    public string ClassName => Value + "Client";

    /// <summary>The folder of the client in the repository, relative to its root, with forward slashes.</summary>
    public string Folder => GeneratedFolder + "/" + Value;

    /// <summary>The lock Kiota writes beside the client, relative to the root of the repository (EP-004-S04).</summary>
    public string LockFile => Folder + "/kiota-lock.json";

    /// <summary>The name of the client of this API; refused when the name of the API holds no letter nor digit.</summary>
    public static ClientName Of(ApiName api)
    {
        ArgumentNullException.ThrowIfNull(api);
        var words = Words(api.Value);
        return words.Length == 0
            ? throw new ClientNameUnderivableException(api)
            : new ClientName(char.IsAsciiDigit(words[0]) ? "Api" + words : words);
    }

    private static string Words(string name) =>
        string.Concat(Word().Matches(name).Select(match => Capitalised(match.Value)));

    [GeneratedRegex("[A-Za-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex Word();

    private static string Capitalised(string word) => char.ToUpperInvariant(word[0]) + word[1..];
}
