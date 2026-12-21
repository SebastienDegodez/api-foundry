using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The .NET project of the SDK of an API in its own repository (PRD of the portal P4.10, EP-007): named after the client of
/// the API (<see cref="ClientName"/>) followed by « .Client » (« AcmePayments.Client »), its code in
/// <c>src/AcmePayments.Client/</c>, what Kiota writes in its <c>Generated/</c> folder, what the team writes in its
/// <c>Custom/</c> folder, and its tests in <c>tests/AcmePayments.Client.Tests/</c>. The client class keeps the name of the client
/// (« AcmePaymentsClient ») and the project name is its namespace.
/// </summary>
public sealed record SdkProject
{
    private SdkProject(ClientName client)
    {
        Client = client;
    }

    public ClientName Client { get; }

    /// <summary>The name of the project and the namespace of its client: <c>AcmePayments.Client</c>.</summary>
    public string Value => Client.Value + ".Client";

    /// <summary>The class of the client: <c>AcmePaymentsClient</c>.</summary>
    public string ClassName => Client.ClassName;

    /// <summary>The folder of the project: <c>src/AcmePayments.Client</c>.</summary>
    public string Folder => "src/" + Value;

    /// <summary>The folder Kiota writes, which only a generation changes: <c>src/AcmePayments.Client/Generated</c>.</summary>
    public string Generated => Folder + "/Generated";

    /// <summary>The folder of the team's own code: <c>src/AcmePayments.Client/Custom</c>.</summary>
    public string Custom => Folder + "/Custom";

    /// <summary>The folder of the tests against the mock: <c>tests/AcmePayments.Client.Tests</c>.</summary>
    public string Tests => "tests/" + Value + ".Tests";

    /// <summary>The project of the SDK of this API; refused as <see cref="ClientName.Of"/> refuses.</summary>
    public static SdkProject Of(ApiName api) => new(ClientName.Of(api));

    /// <summary>Whether this path, relative to the root of the repository, is one Kiota writes.</summary>
    public bool IsGenerated(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.StartsWith(Generated + "/", StringComparison.Ordinal);
    }
}
