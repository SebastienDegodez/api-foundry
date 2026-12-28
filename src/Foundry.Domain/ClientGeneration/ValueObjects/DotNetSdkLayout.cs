namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The SDK in .NET (EP-007): the project <c>AcmePayments.Client</c>, which is its namespace, in <c>src/AcmePayments.Client/</c>, its tests in
/// <c>tests/AcmePayments.Client.Tests/</c>.
/// </summary>
internal sealed record DotNetSdkLayout : SdkLayout
{
    public override string Generated => "Generated";

    public override string Custom => "Custom";

    public override string NameOf(ClientName client) => client.Value + ".Client";

    public override string NamespaceOf(string project) => project;

    public override string FileOf(string project, string folder) => folder + "/" + project + ".csproj";

    public override string TestsOf(string project) => "tests/" + project + ".Tests";
}
