namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The SDK in Java (P4.10): the package <c>acmepayments.client</c> in <c>src/main/java/acmepayments/client/</c>, described by the <c>pom.xml</c> of the
/// repository, its tests in <c>src/test/java/acmepayments/client/</c>, where Maven looks for them.
/// </summary>
internal sealed record JavaSdkLayout : SdkLayout
{
    public override string Generated => "generated";

    public override string Custom => "custom";

    public override string NameOf(ClientName client) => client.Value + ".client";

    public override string FolderOf(string project) => "src/main/java/" + PathOf(project);

    public override string NamespaceOf(string project) => project + "." + Generated;

    public override string FileOf(string project, string folder) => "pom.xml";

    public override string TestsOf(string project) => "src/test/java/" + PathOf(project);

    /// <summary>The path of a package under the root of the sources.</summary>
    private static string PathOf(string package) => package.Replace('.', '/');
}
