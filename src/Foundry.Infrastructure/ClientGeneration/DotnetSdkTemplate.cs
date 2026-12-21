using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The model of the .NET project an SDK repository is initialised with (EP-007), embedded under <c>sdk/dotnet/</c>: the files
/// Foundry creates once beside the code Kiota writes, after which they are the team's. Pinned to Foundry's own versions at the
/// time of the initialisation (Q3): the .NET SDK of its <c>global.json</c>, the Kiota of its <c>.config/dotnet-tools.json</c> and
/// the packages Kiota lists for its client, xunit.v3 and Microcks.Testcontainers of its <c>Directory.Packages.props</c>, the
/// Microcks image of its tests. The contract of the pull request, in <c>contract/</c>, is what the tests import into a Microcks
/// started by Testcontainers (Q2), never the Microcks of the instance.
/// </summary>
internal static class DotnetSdkTemplate
{
    /// <summary>The Microcks the tests of the SDK start, the one Foundry's own tests run.</summary>
    public const string MicrocksImage = "microcks/microcks-uber:1.16.0";

    private const string KiotaTool = "microsoft.openapi.kiota";

    /// <summary>The files created once of the project of the SDK of this contract.</summary>
    public static SdkFiles CreatedOnce(SdkProject project, ServedClientContract contract, IPinnedClientGenerator pinned)
    {
        var values = Values(project, contract, pinned);
        var tests = project.Tests;
        var aot = "tests/" + project.Value + ".AotCheck";
        return new SdkFiles(
        [
            new SdkFile(project.Folder + "/" + project.Value + ".csproj", Render("Client.csproj.txt", values)),
            new SdkFile(project.Custom + "/README.md", Render("Custom-README.md", values)),
            new SdkFile(ContractPath(contract), contract.Content),
            new SdkFile(tests + "/" + project.Value + ".Tests.csproj", Render("Tests.csproj.txt", values)),
            new SdkFile(tests + "/MockTests.cs", Render("MockTests.txt", values)),
            new SdkFile(aot + "/" + project.Value + ".AotCheck.csproj", Render("AotCheck.csproj.txt", values)),
            new SdkFile(aot + "/Program.cs", Render("AotCheck-Program.txt", values)),
            new SdkFile(".github/workflows/ci.yml", Render("ci.yml", values)),
            new SdkFile(".github/dependabot.yml", Render("dependabot.yml", values)),
            new SdkFile("global.json", Resource("sdk/global.json")),
            new SdkFile(".config/dotnet-tools.json", Tools(pinned.Generator().Version)),
            new SdkFile("README.md", Render("README.md", values)),
            new SdkFile("CHANGELOG.md", Render("CHANGELOG.md", values)),
        ]);
    }

    /// <summary>The contract of the pull request, from the root of the repository: <c>contract/acme-payments.yaml</c>.</summary>
    public static string ContractPath(ServedClientContract contract) => "contract/" + ContractFile(contract);

    private static string ContractFile(ServedClientContract contract) => contract.Api.Name.Value + ".yaml";

    private static Dictionary<string, string> Values(SdkProject project, ServedClientContract contract, IPinnedClientGenerator pinned)
    {
        var packages = Directory();
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Api"] = contract.Api.Name.Value,
            ["ServiceName"] = contract.Api.Name.Value,
            ["Version"] = contract.Api.Version.Value,
            ["Project"] = project.Value,
            ["ClassName"] = project.ClassName,
            ["Generated"] = project.Generated,
            ["ContractFile"] = ContractFile(contract),
            ["KiotaVersion"] = pinned.Generator().Version.Value,
            ["KiotaPackages"] = string.Concat(pinned.PackagesOf(ClientLanguage.CSharp)
                .Select(package => $"    <PackageReference Include=\"{package.Name}\" Version=\"{package.Version}\" />\n")),
            ["XunitVersion"] = packages["xunit.v3"],
            ["MicrocksTestcontainersVersion"] = packages["Microcks.Testcontainers"],
            ["MicrocksImage"] = MicrocksImage,
        };
        values["Test"] = Test(NominalCall.Of(contract.Content), values);
        return values;
    }

    /// <summary>The test of the nominal call of the contract on its mock; a test of the client on the mock when the contract has none.</summary>
    private static string Test(NominalCall? call, Dictionary<string, string> values)
    {
        if (call is null)
        {
            return Fill("""
                    [Fact]
                    public void The_client_is_aimed_at_the_mock_of_{{Symbol}}()
                    {
                        var client = Client(new StatusRecorder());

                        Assert.NotNull(client.RequestAdapter.BaseUrl);
                    }

                """, new Dictionary<string, string>(values) { ["Symbol"] = NominalCall.Symbol(values["Api"]) });
        }

        var body = call.Body is null ? string.Empty
            : $"        var body = await KiotaJsonSerializer.DeserializeAsync({Literal(call.Body.Json)}, global::{values["Project"]}.Models.{call.Body.Model}.CreateFromDiscriminatorValue, token);\n";
        var argument = call.Body is null ? "cancellationToken: token" : "body!, cancellationToken: token";
        return $$"""
                /// <summary>{{call.Operation}} answers its example « {{call.Example}} » on the mock.</summary>
                [Fact]
                public async Task {{NominalCall.Symbol(call.Operation)}}_answers_its_example_{{NominalCall.Symbol(call.Example)}}()
                {
                    var token = TestContext.Current.CancellationToken;
                    var status = new StatusRecorder();
                    var client = Client(status);
            {{body}}
                    var answer = await client{{call.Builder}}.{{call.Method}}({{argument}});

                    Assert.Equal({{call.Status}}, status.Status);
                    var expected = JsonNode.Parse({{Literal(call.Answer)}});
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

    private static string Tools(GeneratorVersion kiota) => new JsonObject
    {
        ["version"] = 1,
        ["isRoot"] = true,
        ["tools"] = new JsonObject
        {
            [KiotaTool] = new JsonObject
            {
                ["version"] = kiota.Value,
                ["commands"] = new JsonArray("kiota"),
                ["rollForward"] = false,
            },
        },
    }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n";

    /// <summary>The versions of Foundry's central package management, by package.</summary>
    private static Dictionary<string, string> Directory() =>
        XDocument.Parse(Resource("sdk/Directory.Packages.props")).Descendants("PackageVersion")
            .Where(package => package.Attribute("Include") is not null && package.Attribute("Version") is not null)
            .ToDictionary(package => package.Attribute("Include")!.Value, package => package.Attribute("Version")!.Value, StringComparer.Ordinal);

    /// <summary>The template of the model of this name, its values filled in.</summary>
    private static string Render(string template, IReadOnlyDictionary<string, string> values) => Fill(Resource("sdk/dotnet/" + template), values);

    private static string Fill(string text, IReadOnlyDictionary<string, string> values) =>
        values.Aggregate(text, (filled, value) => filled.Replace("{{" + value.Key + "}}", value.Value, StringComparison.Ordinal));

    private static string Resource(string name)
    {
        using var stream = typeof(DotnetSdkTemplate).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("Missing resource " + name);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
