using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The model of the .NET project an SDK repository is initialised with (EP-007), embedded under <c>sdk/dotnet/</c>: the files
/// Foundry creates once beside the code Kiota writes, after which they are the team's. Pinned to Foundry's own versions at the
/// time of the initialisation (Q3): the .NET SDK of its <c>global.json</c>, the Kiota of its <c>.config/dotnet-tools.json</c> and
/// the packages Kiota lists for its client, xunit.v3 and Microcks.Testcontainers of its <c>Directory.Packages.props</c>, the
/// Microcks image of its tests. The contract of the pull request, in <c>contract/</c> under a name of letters, digits and
/// hyphens (<see cref="SdkProject.Contract"/>), is what the tests import into a Microcks started by Testcontainers (Q2), never
/// the Microcks of the instance. The CI is the one of the forge of the repository, GitHub or Azure DevOps. It also has
/// the pinned Kiota generate the client again from that contract, with the options
/// of <see cref="KiotaOnPath"/> written in the workflow, and refuses a generated file or a lock that differs: both change
/// together. Another workflow or pipeline regenerates the client when a new contract is in force, with the command line of the Foundry that
/// initialised the repository, at its public address (<see cref="SdkRegenerationSettings"/>), both of which the team may change:
/// by a variable of the repository on GitHub, in the file on Azure DevOps. What the contract declares (its title, its version, the name of an operation or of an
/// example) is written escaped for where it lands (<c>{{Api|xml}}</c> in XML, <c>{{Api|xmlComment}}</c> in an XML comment,
/// <c>{{Api|cs}}</c> in a C# string, <c>{{Api|doc}}</c> in a C# documentation comment, <c>{{Api|line}}</c> in a comment or a
/// text of one line, <c>{{Api|code}}</c> in a Markdown code span), never as it is; each value is put in once, so that no value fills in another.
/// </summary>
internal static partial class DotnetSdkTemplate
{
    /// <summary>The Microcks the tests of the SDK start, the one Foundry's own tests run.</summary>
    public const string MicrocksImage = "microcks/microcks-uber:1.16.0";

    /// <summary>The .NET tools of the repository, Kiota pinned among them.</summary>
    internal const string ToolsPath = ".config/dotnet-tools.json";

    /// <summary>Kiota among the .NET tools of a repository.</summary>
    internal const string KiotaTool = "microsoft.openapi.kiota";

    /// <summary>The files created once of the project of the SDK of this contract.</summary>
    public static SdkFiles CreatedOnce(SdkProject project, SdkContract contract, Forge forge, IPinnedClientGenerator pinned, SdkRegenerationSettings foundry)
    {
        ArgumentNullException.ThrowIfNull(foundry);
        var values = ValuesOf(project, contract, pinned, foundry).And(StepsOf(forge));
        var tests = project.Tests;
        var aot = "tests/" + project.Value + ".AotCheck";
        return new SdkFiles(
        [
            new SdkFile(project.File, Render("Client.csproj.txt", values)),
            new SdkFile(project.Custom + "/README.md", Render("Custom-README.md", values)),
            new SdkFile(project.Contract, contract.Content),
            new SdkFile(tests + "/" + project.Value + ".Tests.csproj", Render("Tests.csproj.txt", values)),
            new SdkFile(tests + "/MockTests.cs", Render("MockTests.txt", values)),
            new SdkFile(aot + "/" + project.Value + ".AotCheck.csproj", Render("AotCheck.csproj.txt", values)),
            new SdkFile(aot + "/Program.cs", Render("AotCheck-Program.txt", values)),
            .. PipelinesOf(forge, values),
            new SdkFile("global.json", Resource("sdk/global.json")),
            new SdkFile(ToolsPath, Tools(pinned.Generator().Version)),
            new SdkFile("README.md", Render("README.md", values) + Render("README-" + forge.Identifier + ".md", values)),
            new SdkFile(SdkProject.Changelog, Render("CHANGELOG.md", values)),
        ]);
    }

    /// <summary>
    /// The CI on the forge of the repository, which checks the same on both, and what regenerates the client: the workflows and Dependabot on GitHub, two
    /// pipelines on Azure DevOps. What both regenerations do alike is written once, in <c>sdk/dotnet/regenerate/</c>.
    /// </summary>
    private static IEnumerable<SdkFile> PipelinesOf(Forge forge, TemplateValues values) => forge == Forge.AzureDevOps
        ? [.. new[] { SdkPipelineFile.Checks, SdkPipelineFile.Regeneration }.Select(pipeline => new SdkFile(pipeline.Path, Render(pipeline.Path, values)))]
        :
        [
            new SdkFile(".github/workflows/ci.yml", Render("ci.yml", values)),
            new SdkFile(".github/workflows/regenerate.yml", Render("regenerate.yml", values)),
            new SdkFile(".github/dependabot.yml", Render("dependabot.yml", values)),
        ];

    /// <summary>How the steps of a job of this forge name the folder emptied after it, and where they write what the next one reads.</summary>
    private static Dictionary<string, string> StepsOf(Forge forge) => forge == Forge.AzureDevOps
        ? new() { ["WorkFolder"] = "$AGENT_TEMPDIRECTORY", ["StepOutput"] = "$AGENT_TEMPDIRECTORY/contract" }
        : new() { ["WorkFolder"] = "$RUNNER_TEMP", ["StepOutput"] = "$GITHUB_OUTPUT" };

    private static TemplateValues ValuesOf(SdkProject project, SdkContract contract, IPinnedClientGenerator pinned, SdkRegenerationSettings foundry)
    {
        var packages = Directory();
        var trusted = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Project"] = project.Value,
            ["ProjectFile"] = project.File,
            ["SdkVersion"] = SdkVersion.First.Value,
            ["ClassName"] = project.ClassName,
            ["Generated"] = project.Generated,
            ["Custom"] = project.Custom,
            ["ContractFile"] = project.ContractFile,
            ["KiotaVersion"] = pinned.Generator().Version.Value,
            ["KiotaPackages"] = string.Concat(pinned.PackagesOf(ClientLanguage.CSharp)
                .Select(package => $"    <PackageReference Include=\"{Escaped.Xml(package.Name)}\" Version=\"{Escaped.Xml(package.Version)}\" />\n")),
            ["XunitVersion"] = packages["xunit.v3"],
            ["MicrocksTestcontainersVersion"] = packages["Microcks.Testcontainers"],
            ["MicrocksImage"] = MicrocksImage,
            // Written between the quotes of an expression of the workflow, or of a variable of the pipeline.
            ["FoundryUrl"] = (foundry.Address ?? string.Empty).Replace("'", "%27", StringComparison.Ordinal),
            ["FoundryVersion"] = foundry.Version,
        };
        var declared = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Api"] = contract.Api.Name.Value,
            ["Version"] = contract.Api.Version.Value,
        };
        trusted["Test"] = Test(NominalCall.Of(contract.Content), project, contract.Api.Name);
        return new TemplateValues(trusted, declared);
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
    private static string Render(string template, TemplateValues values) => values.Fill(Whole(Resource("sdk/dotnet/" + template)), template);

    /// <summary>A template with each line <c>{{> name}}</c> replaced by the part of this name, every line of it as far from the margin as that one.</summary>
    private static string Whole(string template) => Part().Replace(template, found =>
        string.Concat(Resource("sdk/dotnet/" + found.Groups["name"].Value).Split('\n')[..^1].Select(line => (line.Length > 0 ? found.Groups["margin"].Value + line : line) + "\n")));

    [GeneratedRegex(@"^(?<margin> *)\{\{> (?<name>[\w/.-]+)\}\}\n", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex Part();

    private static string Resource(string name)
    {
        using var stream = typeof(DotnetSdkTemplate).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("Missing resource " + name);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}

/// <summary>
/// What the workflow that regenerates an SDK is initialised with (EP-007): the public address of this Foundry, none when it is not
/// set (the repository then names it in a variable), and its version, that of the command line the workflow installs.
/// </summary>
internal sealed record SdkRegenerationSettings(string? Address, string Version)
{
    /// <summary>The address given, and the version of this build without the commit it was built from.</summary>
    public static SdkRegenerationSettings Of(string? address) =>
        new(address, (typeof(SdkRegenerationSettings).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? string.Empty).Split('+')[0]);
}

/// <summary>
/// The values of the model: Foundry's own (<see cref="Trusted"/>), written as they are or escaped, and what the contract
/// declares (<see cref="Declared"/>), always escaped: a template that writes one as it is is refused. Each placeholder is
/// replaced once, in one pass, so that a value holding <c>{{…}}</c> is never filled in.
/// </summary>
internal sealed partial record TemplateValues(IReadOnlyDictionary<string, string> Trusted, IReadOnlyDictionary<string, string> Declared)
{
    /// <summary>The same, with these values of Foundry's own.</summary>
    public TemplateValues And(IEnumerable<KeyValuePair<string, string>> trusted) => this with { Trusted = Trusted.Concat(trusted).ToDictionary(StringComparer.Ordinal) };

    public string Fill(string text, string template) => Placeholder().Replace(text, found =>
    {
        var (name, escape) = (found.Groups["name"].Value, found.Groups["escape"].Value);
        if (Declared.TryGetValue(name, out var declared))
        {
            return escape.Length > 0 ? Escaped.As(escape, declared) : throw new InvalidOperationException(template + " writes " + name + " unescaped");
        }

        if (!Trusted.TryGetValue(name, out var trusted))
        {
            throw new InvalidOperationException(template + " names no value " + name);
        }

        return escape.Length > 0 ? Escaped.As(escape, trusted) : trusted;
    });

    [GeneratedRegex(@"\{\{(?<name>\w+)(?:\|(?<escape>\w+))?\}\}", RegexOptions.CultureInvariant)]
    private static partial Regex Placeholder();
}
