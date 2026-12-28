namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The SDK in Python (P4.10): the package <c>acme_payments_client</c> in <c>src/acme_payments_client/</c>, described by the
/// <c>pyproject.toml</c> of the repository, its tests in <c>tests/</c>. Kiota is given the path of the folder it writes,
/// <c>acme_payments_client.generated</c>: it takes the namespace out of the names of the modules wherever it finds it.
/// </summary>
internal sealed record PythonSdkLayout : SdkLayout
{
    public override string Generated => "generated";

    public override string Custom => "custom";

    public override string NameOf(ClientName client) => client.Value + "_client";

    public override string NamespaceOf(string project) => project + "." + Generated;

    public override string FileOf(string project, string folder) => "pyproject.toml";

    public override string TestsOf(string project) => "tests";
}
