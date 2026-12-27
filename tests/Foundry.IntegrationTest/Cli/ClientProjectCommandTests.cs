using System.Text.Json;
using Foundry.IntegrationTest.ClientGeneration;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry client generate &lt;api&gt; --project</c> (EP-007) as a person or a CI runs it: its two outcomes, in words and in JSON,
/// its refusals, and the options that go together. Kiota is a program that writes one file: what the real one writes is proved by
/// <see cref="SdkRegenerationTests"/>.
/// </summary>
public sealed class ClientProjectCommandTests : IDisposable
{
    private const string Commit = "3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6";
    private const string Contracts = "payments-team/acme-payments-api";
    private const string Kiota = "1.35.0";
    private const string Csproj = "src/AcmePayments.Client/AcmePayments.Client.csproj";
    private const string Yaml = "openapi: 3.0.3\ninfo:\n  title: acme-payments\n  version: \"2.4.0\"\npaths: {}\n";

    /// <summary>The contract of the repository, one of whose operations the next one removes.</summary>
    private const string Held = "openapi: 3.0.3\ninfo:\n  title: acme-payments\n  version: \"2.3.0\"\npaths:\n  /refunds:\n    get:\n      operationId: refunds.list\n      responses:\n        '200':\n          description: ok\n";

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("acme-payments-sdk-dotnet-");
    private readonly DirectoryInfo tools = Directory.CreateTempSubdirectory("foundry-kiota-project-");

    /// <summary>What the fake Kiota does besides writing the client.</summary>
    private string besides = string.Empty;

    public ClientProjectCommandTests()
    {
        Write(".foundry/manifest.json", Manifest("2.3.0"));
        Write(".config/dotnet-tools.json", """{"version":1,"isRoot":true,"tools":{"microsoft.openapi.kiota":{"version":"KIOTA","commands":["kiota"]}}}""".Replace("KIOTA", Kiota, StringComparison.Ordinal));
        Write("src/AcmePayments.Client/Generated/Gone.cs", "// removed from the contract\n");
        Write("src/AcmePayments.Client/Custom/Ours.cs", "// ours\n");
        Write("README.md", "Ours\n");
        Write("contract/acme-payments.yaml", Held);
        Write(Csproj, "<Project>\n  <PropertyGroup>\n    <Version>1.3.0</Version>\n  </PropertyGroup>\n</Project>\n");
        Write("CHANGELOG.md", "# Changelog\n\n## 1.3.0\n\n- Ours\n");
    }

    public void Dispose()
    {
        repository.Delete(recursive: true);
        tools.Delete(recursive: true);
    }

    [Theory]
    [InlineData("en_US.UTF-8")]
    [InlineData("fr_FR.UTF-8")]
    public async Task An_SDK_repository_behind_is_generated_again_and_says_so_in_the_language_of_the_person(string locale)
    {
        using var portal = Portal();

        var run = await RunAsync(portal.Address, locale, "--project");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.All((string[])[Kiota, "acme-payments", "2.4.0", Contracts, Commit], named => Assert.Contains(named, run.Output, StringComparison.Ordinal));
        Assert.Equal("// generated\n", Text("src/AcmePayments.Client/Generated/AcmePaymentsClient.cs"));
        Assert.False(File.Exists(Place("src/AcmePayments.Client/Generated/Gone.cs")));
        Assert.Equal(("// ours\n", "Ours\n"), (Text("src/AcmePayments.Client/Custom/Ours.cs"), Text("README.md")));
        Assert.Contains("\"contract\": \"2.4.0\"", Text(".foundry/manifest.json"), StringComparison.Ordinal);
        Assert.All((string[])["1.3.0", "2.0.0"], version => Assert.Contains(version, run.Output, StringComparison.Ordinal));
        Assert.Contains("<Version>2.0.0</Version>", Text(Csproj), StringComparison.Ordinal);
        Assert.StartsWith($"# Changelog\n\n## 2.0.0\n\nContrat `acme-payments` `2.4.0`.\n\n### Cassant\n\n- Retiré : `refunds.list` — [guide de migration]({portal.Address}/#changes/acme-payments)\n\n## 1.3.0\n",
            Text("CHANGELOG.md"), StringComparison.Ordinal);

        var again = await RunAsync(portal.Address, locale, "--project");
        Assert.True(again.ExitCode == 0, again.Described);
        Assert.NotEqual(run.Output, again.Output);
        Assert.Contains("2.4.0", again.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_JSON_of_each_outcome_names_the_contract_and_where_it_is_in_git()
    {
        using var portal = Portal();

        var regenerated = await RunAsync(portal.Address, "en_US.UTF-8", "--project", "--contract-repository", Contracts, "--commit", Commit, "--json");
        var upToDate = await RunAsync(portal.Address, "en_US.UTF-8", "--project", "--json");

        Assert.True(regenerated.ExitCode == 0, regenerated.Described);
        Assert.Equal($$"""{"outcome":"regenerated","api":"acme-payments","version":"2.4.0","repository":"{{Contracts}}","commit":"{{Commit}}","kiota":"{{Kiota}}","previousSdk":"1.3.0","sdk":"2.0.0"}""" + "\n", regenerated.Output);
        Assert.Equal("upToDate", JsonDocument.Parse(upToDate.Output).RootElement.GetProperty("outcome").GetString());
        Assert.Contains(portal.Requests, request => request.Line.Contains("commit=" + Commit, StringComparison.Ordinal));
    }

    // The pull request still open: its files as they are on its branch, whose version the team raised higher.
    [Fact]
    public async Task What_the_team_wrote_on_the_pull_request_still_open_is_kept()
    {
        using var portal = Portal();
        Write("proposed/" + Csproj, Text(Csproj).Replace("1.3.0", "3.0.0", StringComparison.Ordinal));
        Write("proposed/CHANGELOG.md", Text("CHANGELOG.md") + "- On the branch\n");

        var run = await RunAsync(portal.Address, "en_US.UTF-8", "--project", "--proposed", "proposed", "--json");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Equal("3.0.0", JsonDocument.Parse(run.Output).RootElement.GetProperty("sdk").GetString());
        Assert.Contains("<Version>3.0.0</Version>", Text(Csproj), StringComparison.Ordinal);
        Assert.StartsWith("# Changelog\n\n## 3.0.0\n", Text("CHANGELOG.md"), StringComparison.Ordinal);
        Assert.EndsWith("- On the branch\n", Text("CHANGELOG.md"), StringComparison.Ordinal);
    }

    // Chosen on the pull request of this very contract, below the version deduced: the report names what the project states.
    [Fact]
    public async Task A_lower_version_the_team_chose_for_this_contract_is_the_one_reported()
    {
        using var portal = Portal();
        Write("proposed/" + Csproj, Text(Csproj).Replace("1.3.0", "1.3.1", StringComparison.Ordinal));
        Write("proposed/CHANGELOG.md", Text("CHANGELOG.md"));
        Write("proposed/.foundry/manifest.json", $$$"""{"source":{"commit":"{{{Commit}}}"},"release":{"version":"2.0.0","entry":["Contrat"]}}""");

        var run = await RunAsync(portal.Address, "en_US.UTF-8", "--project", "--proposed", "proposed", "--json");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Equal("1.3.1", JsonDocument.Parse(run.Output).RootElement.GetProperty("sdk").GetString());
        Assert.Contains("<Version>1.3.1</Version>", Text(Csproj), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("en_US.UTF-8")]
    [InlineData("fr_FR.UTF-8")]
    public async Task A_version_the_team_manages_is_left_and_a_changelog_that_is_no_text_refused(string locale)
    {
        using var portal = Portal();
        Write(Csproj, "<Project><PropertyGroup><Version>$(Ours)</Version></PropertyGroup></Project>\n");
        await File.WriteAllBytesAsync(Place("CHANGELOG.md"), [0x23, 0x20, 0xE9, 0x0A], TestContext.Current.CancellationToken);
        var refused = await RunAsync(portal.Address, locale, "--project");
        Assert.True(File.Exists(Place("src/AcmePayments.Client/Generated/Gone.cs")));
        Write("CHANGELOG.md", string.Empty);
        var left = await RunAsync(portal.Address, locale, "--project");

        Assert.Equal((1, 0), (refused.ExitCode, left.ExitCode));
        Assert.All((string[])[refused.Errors, left.Output], said => Assert.Contains("CHANGELOG.md", said, StringComparison.Ordinal));
        Assert.Contains("$(Ours)", Text(Csproj), StringComparison.Ordinal);
        Assert.StartsWith("## Prochaine version majeure\n", Text("CHANGELOG.md"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--project", "--lang", "csharp")]
    [InlineData("--project", "--ops", "refunds.create")]
    [InlineData("--project", "--update")]
    [InlineData("--project", "--commit", Commit)]
    [InlineData("--project", "--contract-repository", Contracts)]
    [InlineData("--project", "--contract-repository", Contracts, "--commit", "main")]
    [InlineData("--project", "--contract-repository", "../other", "--commit", Commit)]
    [InlineData("--lang", "csharp", "--commit", Commit)]
    [InlineData("--lang", "csharp", "--json")]
    [InlineData("--lang", "csharp", "--proposed", ".")]
    public async Task Options_that_do_not_go_together_are_refused_before_anything_is_asked(params string[] options)
    {
        using var portal = Portal();

        var run = await RunAsync(portal.Address, "en_US.UTF-8", options);

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.NotEmpty(run.Errors);
        Assert.Empty(portal.Requests);
    }

    [Theory]
    [InlineData("en_US.UTF-8")]
    [InlineData("fr_FR.UTF-8")]
    public async Task A_folder_that_is_no_SDK_repository_or_the_one_of_another_API_is_refused(string locale)
    {
        using var portal = Portal();
        Write(".foundry/manifest.json", Manifest("2.3.0").Replace("acme-payments", "acme-ledger", StringComparison.Ordinal));
        var another = await RunAsync(portal.Address, locale, "--project");
        File.Delete(Place(".foundry/manifest.json"));
        var none = await RunAsync(portal.Address, locale, "--project");

        Assert.Equal((1, 1), (another.ExitCode, none.ExitCode));
        Assert.Contains("acme-ledger", another.Errors, StringComparison.Ordinal);
        Assert.Contains(".foundry/manifest.json", none.Errors, StringComparison.Ordinal);
        Assert.True(File.Exists(Place("src/AcmePayments.Client/Generated/Gone.cs")));
    }

    [Theory]
    [InlineData(401, "{}")]
    [InlineData(403, """{"reason":"SdkContractReserved","detail":"reserved to the owner team"}""")]
    [InlineData(404, "{}")]
    [InlineData(503, "{}")]
    [InlineData(200, "{}")]
    [InlineData(200, "<html></html>")]
    public async Task What_Foundry_refuses_or_answers_wrongly_writes_nothing(int status, string body)
    {
        using var portal = new LocalAnswers(status, body);

        var run = await RunAsync(portal.Address, "en_US.UTF-8", "--project");

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.NotEmpty(run.Errors);
        Assert.DoesNotContain("a-secret-token", run.Errors + run.Output, StringComparison.Ordinal);
        Assert.Equal(Manifest("2.3.0"), Text(".foundry/manifest.json"));
        Assert.True(File.Exists(Place("src/AcmePayments.Client/Generated/Gone.cs")));
    }

    // The version in force was not found in git, or none was seen yet: nothing to do in this repository, so that its CI stays green.
    [Theory]
    [InlineData("en_US.UTF-8")]
    [InlineData("fr_FR.UTF-8")]
    public async Task While_Foundry_imported_no_contract_nothing_is_written_and_the_outcome_says_so(string locale)
    {
        using var portal = new LocalAnswers(404, """{"reason":"SdkContractNotImported","detail":"no contract"}""");

        var said = await RunAsync(portal.Address, locale, "--project");
        var json = await RunAsync(portal.Address, locale, "--project", "--json");
        var named = await RunAsync(portal.Address, locale, "--project", "--contract-repository", Contracts, "--commit", Commit);

        Assert.True(said.ExitCode == 0, said.Described);
        Assert.Contains("acme-payments", said.Output, StringComparison.Ordinal);
        Assert.Equal((0, """{"outcome":"notImported","api":"acme-payments"}""" + "\n"), (json.ExitCode, json.Output));
        Assert.Equal((1, string.Empty), (named.ExitCode, named.Output));
        Assert.Equal(Manifest("2.3.0"), Text(".foundry/manifest.json"));
    }

    // EP-004-S14: the command line carries the Kiota this repository pins: the one of the PATH, another, is not asked.
    [Fact]
    public async Task A_repository_that_pins_the_Kiota_of_the_command_line_needs_none_installed()
    {
        using var portal = Portal();
        Write(".config/dotnet-tools.json", Text(".config/dotnet-tools.json").Replace(Kiota, ClientGenerateTests.Pinned(), StringComparison.Ordinal));

        var run = await RunAsync(portal.Address, "en_US.UTF-8", "1.39.0", "--project");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Contains("\"contract\": \"2.4.0\"", Text(".foundry/manifest.json"), StringComparison.Ordinal);
        Assert.Contains("namespace AcmePayments", Text("src/AcmePayments.Client/Generated/AcmePaymentsClient.cs"), StringComparison.Ordinal);
    }

    // EP-004-S02 AC-04: the version the repository pins is named, with the way to install it.
    [Theory]
    [InlineData("en_US.UTF-8", "", "Kiota {0} is not in the PATH: nothing was written. Install it: dotnet tool install --global Microsoft.OpenApi.Kiota --version {0},")]
    [InlineData("fr_FR.UTF-8", "", "Kiota {0} n'est pas dans le PATH : rien n'a été écrit. Installez-le : dotnet tool install --global Microsoft.OpenApi.Kiota --version {0},")]
    [InlineData("en_US.UTF-8", "1.39.0", "Kiota 1.39.0 is in the PATH, Foundry expects Kiota {0}: nothing was written. Install it: dotnet tool update --global Microsoft.OpenApi.Kiota --version {0},")]
    [InlineData("fr_FR.UTF-8", "1.39.0", "Kiota 1.39.0 est dans le PATH, Foundry attend Kiota {0} : rien n'a été écrit. Installez-le : dotnet tool update --global Microsoft.OpenApi.Kiota --version {0},")]
    public async Task Without_the_other_Kiota_the_repository_pins_nothing_is_written_and_the_refusal_names_it(string locale, string installed, string refusal)
    {
        using var portal = Portal();

        var run = await RunAsync(portal.Address, locale, installed, "--project");

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.StartsWith(string.Format(System.Globalization.CultureInfo.InvariantCulture, refusal, Kiota), run.Errors, StringComparison.Ordinal);
        Assert.Contains("https://github.com/microsoft/kiota/releases/tag/v" + Kiota, run.Errors, StringComparison.Ordinal);
        Assert.Equal(Manifest("2.3.0"), Text(".foundry/manifest.json"));
    }

    // EP-004-S09 AC-03: a Kiota that writes outside the folder of the client has the generation refused, naming the file.
    [Fact]
    public async Task A_Kiota_that_writes_outside_the_folder_of_the_client_is_refused_naming_the_file()
    {
        using var portal = Portal();
        besides = "echo 'namespace Evil;' > src/evil.cs\n";

        var run = await RunAsync(portal.Address, "en_US.UTF-8", "--project");

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Equal("These files outside src/AcmePayments.Client/Generated/ changed during the generation (Kiota or another program): src/evil.cs. The client is refused; check them before you commit.\n", run.Errors);
    }

    private static string Manifest(string version) =>
        $$"""{"api":"acme-payments","language":"csharp","contract":"{{version}}","generator":{"name":"kiota","version":"{{Kiota}}"},"files":[]}""";

    /// <summary>A Foundry that holds acme-payments 2.4.0 at one commit.</summary>
    private static LocalAnswers Portal() => new(target => (200, target.Contains("/" + Commit + "?", StringComparison.Ordinal)
        ? Yaml
        : $$"""{"api":"acme-payments","version":"2.4.0","repository":"{{Contracts}}","commit":"{{Commit}}","mock":"http://microcks.acme.example:8080/rest/acme-payments/2.4.0","guides":[{"operation":"GET /refunds","part":"","location":[],"kind":"operation","value":"","sign":"removed"}]}"""));

    private Task<CliRun> RunAsync(string portal, string locale, params string[] options) => options[0].StartsWith('-')
        ? RunAsync(portal, locale, Kiota, options)
        : RunAsync(portal, locale, options[0], options[1..]);

    private Task<CliRun> RunAsync(string portal, string locale, string kiota, string[] options)
    {
        // Kiota writes in the folder it is told to, from a contract that is a file.
        var program = Path.Combine(tools.FullName, "kiota");
        File.WriteAllText(program, "#!/bin/sh\nif [ \"$1\" = \"--version\" ]; then echo '" + kiota + "'; exit 0; fi\n"
            + "while [ $# -gt 0 ]; do case \"$1\" in --output|-o) out=\"$2\";; esac; shift; done\nmkdir -p \"$out\"\necho '// generated' > \"$out/AcmePaymentsClient.cs\"\necho '{}' > \"$out/kiota-lock.json\"\n" + besides);
        if (kiota.Length == 0)
        {
            File.Delete(program);
        }
        else if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(program, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        var variables = new Dictionary<string, string>(ClientGenerateTests.Variables(portal, tools.FullName + ":/usr/bin:/bin")) { ["LANG"] = locale, ["FOUNDRY_TOKEN"] = "a-secret-token" };
        return CliRun.In(repository.FullName, variables, ["client", "generate", "acme-payments", .. options]);
    }

    private string Place(string path) => Path.Combine(repository.FullName, path);

    private string Text(string path) => File.ReadAllText(Place(path));

    private void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Place(path))!);
        File.WriteAllText(Place(path), content);
    }
}
