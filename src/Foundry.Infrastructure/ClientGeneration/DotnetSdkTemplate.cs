using System.Xml.Linq;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// What the model of an SDK repository (<see cref="SdkTemplate"/>) has of its own in .NET: a project compatible with Native AOT and its tests, pinned to
/// the packages Kiota lists for its client and to the xunit.v3 and Microcks.Testcontainers of Foundry's <c>Directory.Packages.props</c>, on GitHub or on Azure DevOps.
/// </summary>
internal static class DotnetSdkTemplate
{
    public static SdkFiles CreatedOnce(SdkTemplate template, Forge forge)
    {
        var project = template.Project;
        var values = template.ValuesFor(forge, ValuesOf(template));
        var tests = project.Tests;
        var aot = "tests/" + project.Value + ".AotCheck";
        return new SdkFiles(
        [
            new SdkFile(project.File, template.Render("Client.csproj.txt", values)),
            new SdkFile(project.Custom + "/README.md", template.Render("Custom-README.md", values)),
            new SdkFile(project.Contract, template.Contract.Content),
            new SdkFile(tests + "/" + project.Value + ".Tests.csproj", template.Render("Tests.csproj.txt", values)),
            new SdkFile(tests + "/MockTests.cs", template.Render("MockTests.txt", values)),
            new SdkFile(aot + "/" + project.Value + ".AotCheck.csproj", template.Render("AotCheck.csproj.txt", values)),
            new SdkFile(aot + "/Program.cs", template.Render("AotCheck-Program.txt", values)),
            .. PipelinesOf(template, forge, values),
            .. template.Toolchain(),
            new SdkFile("README.md", template.Render("README.md", values) + template.Render("README-" + forge.Identifier + ".md", values)),
            new SdkFile(SdkProject.Changelog, template.Render("CHANGELOG.md", values)),
        ]);
    }

    /// <summary>
    /// The CI on the forge of the repository, which checks the same on both, and what regenerates the client: the workflows and Dependabot on GitHub, two
    /// pipelines on Azure DevOps. What both regenerations do alike is written once, in <c>sdk/shared/regenerate/</c>.
    /// </summary>
    private static IEnumerable<SdkFile> PipelinesOf(SdkTemplate template, Forge forge, TemplateValues values) => forge == Forge.AzureDevOps
        ? [.. new[] { SdkPipelineFile.Checks, SdkPipelineFile.Regeneration }.Select(pipeline => new SdkFile(pipeline.Path, template.Render(pipeline.Path, values)))]
        : template.GitHubWorkflows(values);

    private static Dictionary<string, string> ValuesOf(SdkTemplate template)
    {
        var packages = Directory();
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["KiotaPackages"] = string.Concat(template.Pinned.PackagesOf(ClientLanguage.CSharp)
                .Select(package => $"    <PackageReference Include=\"{Escaped.Xml(package.Name)}\" Version=\"{Escaped.Xml(package.Version)}\" />\n")),
            ["XunitVersion"] = packages["xunit.v3"],
            ["MicrocksTestcontainersVersion"] = packages["Microcks.Testcontainers"],
            ["Test"] = Test(NominalCall.Of(template.Contract.Content, KiotaSyntax.CSharp), template.Project, template.Contract.Api.Name),
        };
    }

    /// <summary>The test of the nominal call of the contract on its mock; a test of the client on the mock when the contract has none.</summary>
    private static string Test(NominalCall? call, SdkProject project, ApiName api)
    {
        if (call is null)
        {
            return $$"""
                    /// <summary>The client is aimed at the mock: the contract has no example of a 2xx answer to call it with.</summary>
                    [Fact]
                    public void The_client_is_aimed_at_the_mock_of_{{NominalCall.Identifier(api.Value)}}()
                    {
                        var adapter = Adapter(new StatusRecorder());

                        _ = new global::{{project.Value}}.{{project.ClassName}}(adapter);

                        Assert.Equal(MockEndpoint(), adapter.BaseUrl);
                    }

                """;
        }

        var body = call.Body is null ? string.Empty
            : $"        var body = await KiotaJsonSerializer.DeserializeAsync({Literal(call.Body.Json)}, global::{project.Value}.Models.{call.Body.Model}.CreateFromDiscriminatorValue, token);\n";
        var argument = call.Body is null ? "cancellationToken: token" : "body!, cancellationToken: token";
        return $$"""
                /// <summary>{{Escaped.Doc(call.Operation)}} answers its example « {{Escaped.Doc(call.Example)}} » on the mock.</summary>
                [Fact]
                public async Task {{NominalCall.Identifier(call.Operation)}}_answers_its_example_{{NominalCall.Symbol(call.Example)}}()
                {
                    var token = TestContext.Current.CancellationToken;
                    var status = new StatusRecorder();
                    var client = new global::{{project.Value}}.{{project.ClassName}}(Adapter(status));
            {{body}}
                    var answer = await client{{call.Builder}}.{{call.Method}}({{argument}});

                    Assert.Equal({{call.Status}}, status.Status);
                    // Each is written by the model: it spells a date its own way, and leaves out what is only read.
                    var example = await KiotaJsonSerializer.DeserializeAsync({{Literal(call.Answer.Json)}}, global::{{project.Value}}.Models.{{call.Answer.Model}}.CreateFromDiscriminatorValue, token);
                    var expected = JsonNode.Parse(await KiotaJsonSerializer.SerializeAsStringAsync(example!, serializeOnlyChangedValues: false, token));
                    var received = JsonNode.Parse(await KiotaJsonSerializer.SerializeAsStringAsync(answer!, serializeOnlyChangedValues: false, token));
                    Assert.True(JsonNode.DeepEquals(expected, received), "expected " + expected!.ToJsonString() + ", received " + received!.ToJsonString());
                }

            """;
    }

    /// <summary>A C# raw string literal of this text, with more quotes than it holds in a row.</summary>
    private static string Literal(string text)
    {
        var quotes = new string('"', Math.Max(3, LongestQuotes(text) + 1));
        return quotes + text + quotes;
    }

    private static int LongestQuotes(string text)
    {
        var (longest, run) = (0, 0);
        foreach (var character in text)
        {
            run = character == '"' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        return longest;
    }

    /// <summary>The versions of Foundry's central package management, by package.</summary>
    private static Dictionary<string, string> Directory() =>
        XDocument.Parse(SdkTemplate.Resource("sdk/Directory.Packages.props")).Descendants("PackageVersion")
            .Where(package => package.Attribute("Include") is not null && package.Attribute("Version") is not null)
            .ToDictionary(package => package.Attribute("Include")!.Value, package => package.Attribute("Version")!.Value, StringComparer.Ordinal);
}
