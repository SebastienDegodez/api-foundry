using System.Text.RegularExpressions;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The project of the SDK of an API in its own repository (PRD of the portal P4.10, EP-007), in a language, which names and places it
/// (<see cref="SdkLayout"/>): <c>AcmePayments.Client</c> in .NET, <c>acme_payments_client</c> in Python, <c>acmepayments.client</c> in Java, its code in a folder
/// of its own under <c>src/</c>: what Kiota writes in one of its folders, what the team writes in another. The client class keeps the name of the client
/// (« AcmePaymentsClient »). The contract of the repository is
/// <c>contract/acme-payments.yaml</c>: the runs of letters and digits of the name of the API, in lower case, joined by
/// hyphens, so that no name a contract declares writes elsewhere in the repository.
/// </summary>
public sealed partial record SdkProject
{
    /// <summary>The file that tells the versions of the SDK, the last one first.</summary>
    public const string Changelog = "CHANGELOG.md";

    private SdkProject(ClientName client) => Client = client;

    public ClientName Client { get; }

    /// <summary>The language of the SDK.</summary>
    public ClientLanguage Language => Client.Language;

    /// <summary>The name of the project: <c>AcmePayments.Client</c>, <c>acme_payments_client</c>.</summary>
    public string Value => Layout.NameOf(Client);

    /// <summary>The namespace of its client: <c>AcmePayments.Client</c>, <c>acme_payments_client.generated</c>.</summary>
    public string Namespace => Layout.NamespaceOf(Value);

    /// <summary>The class of the client: <c>AcmePaymentsClient</c>.</summary>
    public string ClassName => Client.ClassName;

    /// <summary>The folder of the project: <c>src/AcmePayments.Client</c>, <c>src/acme_payments_client</c>, <c>src/main/java/acmepayments/client</c>.</summary>
    public string Folder => Layout.FolderOf(Value);

    /// <summary>The file of the project, which states the version of the SDK: <c>src/AcmePayments.Client/AcmePayments.Client.csproj</c>, <c>pyproject.toml</c>, <c>pom.xml</c>.</summary>
    public string File => Layout.FileOf(Value, Folder);

    /// <summary>The folder Kiota writes, which only a generation changes: <c>src/AcmePayments.Client/Generated</c>, <c>src/acme_payments_client/generated</c>.</summary>
    public string Generated => Folder + "/" + Layout.Generated;

    /// <summary>The folder of the team's own code: <c>src/AcmePayments.Client/Custom</c>, <c>src/acme_payments_client/custom</c>.</summary>
    public string Custom => Folder + "/" + Layout.Custom;

    /// <summary>The folder of the tests against the mock: <c>tests/AcmePayments.Client.Tests</c>, <c>tests</c>.</summary>
    public string Tests => Layout.TestsOf(Value);

    /// <summary>The name of the file of the contract the repository holds: <c>acme-payments.yaml</c>.</summary>
    public string ContractFile => string.Join('-', Word().Matches(Client.Api.Value).Select(word => word.Value.ToLowerInvariant())) + ".yaml";

    /// <summary>The file of the contract the repository holds, from its root: <c>contract/acme-payments.yaml</c>.</summary>
    public string Contract => "contract/" + ContractFile;

    private SdkLayout Layout => SdkLayout.Of(Language);

    /// <summary>The project of the SDK of this API in this language; refused as <see cref="ClientName.Of(ApiName, ClientLanguage)"/> refuses.</summary>
    public static SdkProject Of(SdkTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return new(ClientName.Of(target.Api, target.Language));
    }

    /// <summary>Who owns this path, relative to the root of the repository.</summary>
    public SdkOwnership OwnershipOf(string path) => path switch
    {
        _ when path == Contract || IsGenerated(path) => SdkOwnership.Generated,
        _ when path == File => SdkOwnership.CreatedOnceButVersion,
        Changelog => SdkOwnership.CreatedOnceButHeadEntry,
        _ => SdkOwnership.CreatedOnce,
    };

    /// <summary>Whether this path, relative to the root of the repository, is one Kiota writes.</summary>
    public bool IsGenerated(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.StartsWith(Generated + "/", StringComparison.Ordinal);
    }

    [GeneratedRegex("[A-Za-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex Word();
}
