using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The model of the project an SDK repository is initialised with (EP-007), whatever its language: the files
/// Foundry creates once beside the code Kiota writes, after which they are the team's, embedded under <c>sdk/&lt;stack&gt;/</c> for what a
/// language has of its own and <c>sdk/shared/</c> for the rest. Pinned to Foundry's own versions at the
/// time of the initialisation (Q3): the .NET SDK of its <c>global.json</c> and the Kiota of its <c>.config/dotnet-tools.json</c>, which the CI
/// runs whatever the language, the Microcks image of its tests. The contract of the pull request, in <c>contract/</c> under a name of letters, digits and
/// hyphens (<see cref="SdkProject.Contract"/>), is what the tests import into a Microcks started by Testcontainers (Q2), never
/// the Microcks of the instance. The CI is the one of the forge of the repository. It also has
/// the pinned Kiota generate the client again from that contract, with the options
/// of <see cref="KiotaOnPath"/> written in the workflow, and refuses a generated file or a lock that differs: both change
/// together. Another workflow or pipeline regenerates the client when a new contract is in force, with the command line of the Foundry that
/// initialised the repository, at its public address (<see cref="SdkRegenerationSettings"/>), both of which the team may change:
/// by a variable of the repository on GitHub, in the file on Azure DevOps. What the contract declares (its title, its version, the name of an operation or of an
/// example) is written escaped for where it lands (<see cref="Escaped"/>), never as it is; each value is put in once, so that no value fills in another.
/// </summary>
internal sealed partial record SdkTemplate(SdkProject Project, SdkContract Contract, IPinnedClientGenerator Pinned, SdkRegenerationSettings Foundry)
{
    /// <summary>The Microcks the tests of the SDK start, the one Foundry's own tests run.</summary>
    public const string MicrocksImage = "microcks/microcks-uber:1.16.0";

    /// <summary>The .NET tools of the repository, Kiota pinned among them.</summary>
    internal const string ToolsPath = ".config/dotnet-tools.json";

    /// <summary>Kiota among the .NET tools of a repository.</summary>
    internal const string KiotaTool = "microsoft.openapi.kiota";

    /// <summary>The files created once of the project of the SDK of this contract, on this forge.</summary>
    public static SdkFiles CreatedOnce(SdkTemplate template, Forge forge) => template.Project.Language.Stack switch
    {
        "python" => PythonSdkTemplate.CreatedOnce(template),
        "java" => JavaSdkTemplate.CreatedOnce(template),
        _ => DotnetSdkTemplate.CreatedOnce(template, forge),
    };

    /// <summary>The Kiota the CI of the repository runs, and the .NET it runs on.</summary>
    public IEnumerable<SdkFile> Toolchain() =>
    [
        new SdkFile("global.json", Resource("sdk/global.json")),
        new SdkFile(ToolsPath, Tools(Pinned.Generator().Version)),
    ];

    /// <summary>The workflows of GitHub, which check the client and generate it again, and Dependabot.</summary>
    public IEnumerable<SdkFile> GitHubWorkflows(TemplateValues values) =>
    [
        new SdkFile(".github/workflows/ci.yml", Render("ci.yml", values)),
        new SdkFile(".github/workflows/regenerate.yml", Render("regenerate.yml", values)),
        new SdkFile(".github/dependabot.yml", Render("dependabot.yml", values)),
    ];

    /// <summary>The values every language writes, and these of its own.</summary>
    public TemplateValues ValuesFor(Forge forge, IEnumerable<KeyValuePair<string, string>> own)
    {
        var trusted = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Project"] = Project.Value,
            ["Namespace"] = Project.Namespace,
            ["Language"] = Project.Language.Value,
            ["Stack"] = Project.Language.Stack,
            ["ProjectFile"] = Project.File,
            ["SdkVersion"] = SdkVersion.First.Value,
            ["ClassName"] = Project.ClassName,
            ["Generated"] = Project.Generated,
            ["Custom"] = Project.Custom,
            ["ContractFile"] = Project.ContractFile,
            ["Contract"] = Project.Contract,
            ["KiotaVersion"] = Pinned.Generator().Version.Value,
            ["MicrocksImage"] = MicrocksImage,
            // Written between the quotes of an expression of the workflow, or of a variable of the pipeline.
            ["FoundryUrl"] = (Foundry.Address ?? string.Empty).Replace("'", "%27", StringComparison.Ordinal),
            ["FoundryVersion"] = Foundry.Version,
        };
        var declared = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Api"] = Contract.Api.Name.Value,
            ["Version"] = Contract.Api.Version.Value,
        };
        return new TemplateValues(trusted, declared).And(StepsOf(forge)).And(own);
    }

    /// <summary>The template of the model of this name, its values filled in.</summary>
    public string Render(string template, TemplateValues values) => values.Fill(Whole(Model(template)), template);

    internal static string Resource(string name)
    {
        using var stream = Embedded(name) ?? throw new InvalidOperationException("Missing resource " + name);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>How the steps of a job of this forge name the folder emptied after it, and where they write what the next one reads.</summary>
    private static Dictionary<string, string> StepsOf(Forge forge) => forge == Forge.AzureDevOps
        ? new() { ["WorkFolder"] = "$AGENT_TEMPDIRECTORY", ["StepOutput"] = "$AGENT_TEMPDIRECTORY/contract" }
        : new() { ["WorkFolder"] = "$RUNNER_TEMP", ["StepOutput"] = "$GITHUB_OUTPUT" };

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

    /// <summary>A template with each line <c>{{> name}}</c> replaced by the part of this name, itself whole, every line of it as far from the margin as that one.</summary>
    private string Whole(string template) => Part().Replace(template, found =>
        string.Concat(Whole(Model(found.Groups["name"].Value)).Split('\n')[..^1].Select(line => (line.Length > 0 ? found.Groups["margin"].Value + line : line) + "\n")));

    /// <summary>The text of a template: that of the language, else the one they share.</summary>
    private string Model(string name)
    {
        var own = "sdk/" + Project.Language.Stack + "/" + name;
        return Resource(IsEmbedded(own) ? own : "sdk/shared/" + name);
    }

    private static bool IsEmbedded(string name)
    {
        using var stream = Embedded(name);
        return stream is not null;
    }

    private static Stream? Embedded(string name) => typeof(SdkTemplate).Assembly.GetManifestResourceStream(name);

    [GeneratedRegex(@"^(?<margin> *)\{\{> (?<name>[\w/.-]+)\}\}\n", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex Part();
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
