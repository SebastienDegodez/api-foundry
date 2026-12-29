using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// What the model of an SDK repository (<see cref="SdkTemplate"/>) has of its own in Java (P4.10): a library described by its <c>pom.xml</c>, built and
/// tested by Maven (Q2), its tests in JUnit. It asks for the packages Kiota lists for its client, each at the version it lists. On GitHub only: Azure DevOps
/// is refused when the repository is given.
/// </summary>
internal static class JavaSdkTemplate
{
    /// <summary>The last line of JUnit that runs on the oldest Java.</summary>
    private const string JUnit = "5.14.5";
    private const string MicrocksTestcontainers = "0.5.1";

    /// <summary>What Testcontainers logs through, at the version of the interface it asks for.</summary>
    private const string Slf4j = "1.7.36";

    /// <summary>The oldest Java the libraries of Kiota support, and the last one these versions are tried on.</summary>
    private const string Oldest = "8";
    private const string Latest = "21";

    /// <summary>The longest JSON the test spells, in bytes: Java holds a text of 65535, where some characters take half as much again.</summary>
    private const int LongestJson = 40_000;

    public static SdkFiles CreatedOnce(SdkTemplate template)
    {
        var project = template.Project;
        var values = template.ValuesFor(Forge.GitHub, ValuesOf(template));
        return new SdkFiles(
        [
            new SdkFile(project.File, template.Render("pom.xml.txt", values)),
            new SdkFile(project.Custom + "/README.md", template.Render("Custom-README.md", values)),
            new SdkFile(project.Contract, template.Contract.Content),
            new SdkFile(project.Tests + "/MockTest.java", template.Render("MockTest.txt", values)),
            .. template.GitHubWorkflows(values),
            .. template.Toolchain(),
            new SdkFile("README.md", template.Render("README.md", values)),
            new SdkFile(SdkProject.Changelog, template.Render("CHANGELOG.md", values)),
        ]);
    }

    private static Dictionary<string, string> ValuesOf(SdkTemplate template)
    {
        var project = template.Project;
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["GroupId"] = project.Client.Value,
            ["ArtifactId"] = Path.GetFileNameWithoutExtension(project.ContractFile) + "-client",
            ["KiotaPackages"] = string.Concat(template.Pinned.PackagesOf(ClientLanguage.Java).Select(Dependency)),
            ["JUnitVersion"] = JUnit,
            ["MicrocksTestcontainersVersion"] = MicrocksTestcontainers,
            ["Slf4jVersion"] = Slf4j,
            ["OldestJava"] = Oldest,
            ["LatestJava"] = Latest,
            ["Test"] = NominalCall.Of(template.Contract.Content, KiotaSyntax.Java) is { } call && IsWritten(call) ? Test(call, project) : Aimed(project),
        };
    }

    private static bool IsWritten(NominalCall call) => IsWritten(call.Answer.Json) && IsWritten(call.Body?.Json ?? string.Empty);

    private static bool IsWritten(string json) => Encoding.UTF8.GetByteCount(json) <= LongestJson;

    private static string Dependency(ClientPackage package) => $"""
            <dependency>
              <groupId>{Escaped.Xml(package.Name.Split(':')[0])}</groupId>
              <artifactId>{Escaped.Xml(package.Name.Split(':')[1])}</artifactId>
              <version>{Escaped.Xml(package.Version)}</version>
            </dependency>

        """;

    private static string Aimed(SdkProject project) => $$"""
            @Test
            void theClientIsAimedAtTheMock() {
                // The contract has no example of a 2xx answer this test could call it with: add your own.
                RequestAdapter adapter = adapter();
                new {{project.ClassName}}(adapter);

                assertEquals(mockAddress, adapter.getBaseUrl());
            }

        """;

    /// <summary>The test of the nominal call of the contract on its mock, its models named in full, so that no name of a schema hides one of the test; no variable has the name of a package, all in lower case, which it would hide.</summary>
    private static string Test(NominalCall call, SdkProject project)
    {
        var models = project.Namespace + ".models.";
        var (body, argument) = call.Body is { Model: { } model }
            ? ($"        {models}{model} sentBody = KiotaJsonSerialization.deserialize(\"{Escaped.Java(call.Body.Json)}\", {models}{model}::createFromDiscriminatorValue);\n", "sentBody")
            : (string.Empty, string.Empty);
        var answer = models + call.Answer.Model;
        return $$"""
                @Test
                void answersTheExampleOf{{NominalCall.Symbol(call.Operation)}}() throws IOException {
                    // {{Escaped.JavaLine(call.Operation)}} answers its example "{{Escaped.JavaLine(call.Example)}}" on the mock.
                    {{project.ClassName}} aimedClient = new {{project.ClassName}}(adapter());
            {{body}}
                    {{answer}} receivedAnswer = aimedClient{{call.Builder}}.{{call.Method}}({{argument}});

                    assertEquals({{call.Status}}, lastStatus);
                    assertAnswers("{{Escaped.Java(call.Answer.Json)}}", {{answer}}::createFromDiscriminatorValue, receivedAnswer);
                }

            """;
    }
}
