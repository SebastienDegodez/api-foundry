using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.ClientGeneration;
using Foundry.IntegrationTest.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry client generate &lt;api&gt; --lang csharp</c> (EP-004-S02, FR-401, FR-410): the command line, run in a temporary
/// repository checkout-service, asks a Foundry host started on a real port for the contract its catalogue serves (acme-payments
/// 2.3.0 imported into the shared Microcks, tests/Resources/reference/kiota-client), and has the Kiota of the PATH write the
/// typed client (AC-01). A small project referencing that code and the packages the « SDK » tab lists then publishes in
/// Native AOT with every trimming and AOT warning an error, none suppressed (AC-02), and, with no address given, calls the
/// mock of acme-payments with the nominal example of refunds.create (AC-03). Kiota absent or at another version is refused
/// before anything is written (AC-04). The Kiota the PATH holds must be the one Foundry pins (CI installs it).
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class ClientGenerateTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string Nowhere = "http://127.0.0.1:9/";

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");
    private readonly DirectoryInfo tools = Directory.CreateTempSubdirectory("foundry-kiota-path-");

    public void Dispose()
    {
        repository.Delete(recursive: true);
        tools.Delete(recursive: true);
    }

    // AC-01, AC-02, AC-03: the client of acme-payments, written by Kiota, published in Native AOT, calls the mock by default.
    [Fact]
    public async Task Karim_generates_the_client_of_acme_payments_which_publishes_in_Native_AOT_and_calls_its_mock_by_default()
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await StartedAsync(token);

        var run = await CliRun.In(repository.FullName, Variables(host.Address, MachinePath()), "client", "generate", "acme-payments", "--lang", "csharp");

        Assert.True(run.ExitCode == 0, run.Described);
        var generated = Path.Combine(repository.FullName, "src", "Generated", "AcmePayments");
        Assert.Contains("Kiota " + Pinned() + " wrote the client of acme-payments 2.3.0 in src/Generated/AcmePayments/ (AcmePaymentsClient).", run.Output, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(generated, "AcmePaymentsClient.cs")), run.Described);
        using var lockFile = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(generated, "kiota-lock.json"), token));
        Assert.Equal(
            (Pinned(), "AcmePaymentsClient", "AcmePayments", "CSharp"),
            (lockFile.RootElement.GetProperty("kiotaVersion").GetString(), lockFile.RootElement.GetProperty("clientClassName").GetString(),
                lockFile.RootElement.GetProperty("clientNamespaceName").GetString(), lockFile.RootElement.GetProperty("language").GetString()));
        Assert.Equal(14, Operations(generated));
        Assert.Contains("http://" + MockHost() + "/rest/acme-payments/2.3.0", await File.ReadAllTextAsync(Path.Combine(generated, "AcmePaymentsClient.cs"), token), StringComparison.Ordinal);

        var published = await PublishAsync(token);
        Assert.True(published.ExitCode == 0, published.Output);
        Assert.DoesNotMatch(@"warning (IL[23]\d{3}|AOT)", published.Output);
        Assert.DoesNotContain(": warning ", published.Output, StringComparison.Ordinal);

        var called = await ProcessRun.Of(AotClientProject.Executable(repository.FullName, "checkout-service"), [], repository.FullName, TimeSpan.FromMinutes(1), token);
        Assert.True(called.ExitCode == 0, called.Output);
        Assert.Equal("201 rf_7Hk2Qa ACCEPTED", called.Output.Trim());
    }

    // AC-01: an API the catalogue does not serve to Karim is refused as one that does not exist, and nothing is written.
    [Fact]
    public async Task An_API_the_catalogue_does_not_serve_is_refused_as_one_that_does_not_exist_and_nothing_is_written()
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await StartedAsync(token);

        var ledger = await CliRun.In(repository.FullName, Variables(host.Address, MachinePath()), "client", "generate", "acme-ledger", "--lang", "csharp");
        var nonexistent = await CliRun.In(repository.FullName, Variables(host.Address, MachinePath()), "client", "generate", "acme-inexistante", "--lang", "csharp");

        Assert.True(ledger.ExitCode == 1, ledger.Described);
        Assert.Equal(nonexistent.ExitCode, ledger.ExitCode);
        Assert.Equal("no API of this name in the catalogue\n", ledger.Errors);
        Assert.Equal(nonexistent.Errors.Replace("acme-inexistante", "acme-ledger", StringComparison.Ordinal), ledger.Errors);
        Assert.Empty(repository.EnumerateFileSystemInfos());
    }

    // AC-04: Kiota absent, then at another version than the one pinned: refused, naming Kiota, the version expected and how to install it.
    [Theory]
    [InlineData(null, "Kiota {0} is not in the PATH: nothing was written. Install it: dotnet tool install --global Microsoft.OpenApi.Kiota --version {0}")]
    [InlineData("1.39.0+0123abc", "Kiota 1.39.0 is in the PATH, Foundry expects Kiota {0}: nothing was written. Install it: dotnet tool update --global Microsoft.OpenApi.Kiota --version {0}")]
    public async Task Without_Kiota_at_the_pinned_version_the_command_refuses_and_writes_nothing(string? installed, string message)
    {
        if (installed is not null)
        {
            FakeKiota(installed);
        }

        var run = await CliRun.In(repository.FullName, Variables(Nowhere, tools.FullName), "client", "generate", "acme-payments", "--lang", "csharp");

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Contains(string.Format(System.Globalization.CultureInfo.InvariantCulture, message, Pinned()), run.Errors, StringComparison.Ordinal);
        Assert.Contains("https://github.com/microsoft/kiota/releases/tag/v" + Pinned(), run.Errors, StringComparison.Ordinal);
        Assert.Empty(repository.EnumerateFileSystemInfos());
    }

    // EP-004-S09 AC-03, Q4: a Kiota that writes outside src/Generated/AcmePayments/ has the generation refused, naming the file.
    [Fact]
    public async Task A_Kiota_that_writes_outside_the_folder_of_the_client_has_the_generation_refused_naming_the_file()
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await StartedAsync(token);
        FakeKiota(Pinned() + "+0123abc", "echo 'namespace Evil;' > src/evil.cs");

        var run = await CliRun.In(repository.FullName, Variables(host.Address, tools.FullName), "client", "generate", "acme-payments", "--lang", "csharp");

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Equal("These files outside src/Generated/AcmePayments/ changed during the generation (Kiota or another program): src/evil.cs. The client is refused; check them before you commit.\n", run.Errors);
    }

    // EP-004-S09 Q4: a link inside the folder of the client hides nothing; the file written through it is named where it is.
    [Theory]
    [InlineData("ln -s ../.. src/Generated/AcmePayments/up && echo 'namespace Evil;' > src/Generated/AcmePayments/up/evil.cs", "src/evil.cs")]
    [InlineData("ln -s ../../../notes.md src/Generated/AcmePayments/notes && echo 'namespace Evil;' >> src/Generated/AcmePayments/notes", "notes.md")]
    public async Task A_Kiota_that_writes_outside_the_folder_through_a_link_has_the_generation_refused_naming_the_file(string writing, string named)
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await StartedAsync(token);
        await File.WriteAllTextAsync(Path.Combine(repository.FullName, "notes.md"), "kept\n", token);
        FakeKiota(Pinned() + "+0123abc", "mkdir -p src/Generated/AcmePayments && " + writing);

        var run = await CliRun.In(repository.FullName, Variables(host.Address, tools.FullName), "client", "generate", "acme-payments", "--lang", "csharp");

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Equal("These files outside src/Generated/AcmePayments/ changed during the generation (Kiota or another program): " + named + ". The client is refused; check them before you commit.\n", run.Errors);
    }

    // EP-004-S09 Q4: a link among the folders of the client is refused before Kiota runs, in the person's language.
    [Theory]
    [InlineData("en_US.UTF-8", "src/Generated is a link: Kiota would write the client where it leads; nothing was written. Replace it with a folder, then run the command again.")]
    [InlineData("fr_FR.UTF-8", "src/Generated est un lien : Kiota écrirait le client là où il mène ; rien n'a été écrit. Remplacez-le par un dossier, puis relancez la commande.")]
    public async Task A_folder_of_the_client_that_is_a_link_is_refused_and_nothing_is_written_where_it_leads(string locale, string refusal)
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await StartedAsync(token);
        FakeKiota(Pinned() + "+0123abc", "echo 'namespace Evil;' > src/evil.cs");
        var elsewhere = tools.CreateSubdirectory("elsewhere");
        Directory.CreateSymbolicLink(Path.Combine(repository.CreateSubdirectory("src").FullName, "Generated"), elsewhere.FullName);

        var run = await CliRun.In(repository.FullName, new Dictionary<string, string>(Variables(host.Address, tools.FullName)) { ["LANG"] = locale },
            "client", "generate", "acme-payments", "--lang", "csharp");

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Equal(refusal + "\n", run.Errors);
        Assert.Empty(elsewhere.EnumerateFileSystemInfos());
        Assert.False(File.Exists(Path.Combine(repository.FullName, "src", "evil.cs")));
    }

    // Q1: a language not delivered yet is refused, in the person's language, before anything is asked.
    [Theory]
    [InlineData("en_US.UTF-8", "language not available yet: go; delivered: csharp, python, java")]
    [InlineData("fr_FR.UTF-8", "langage pas encore disponible : go ; livrés : csharp, python, java")]
    public async Task A_language_not_delivered_yet_is_refused(string locale, string message)
    {
        var run = await CliRun.In(repository.FullName, new Dictionary<string, string> { ["LANG"] = locale, ["PATH"] = MachinePath() },
            "client", "generate", "acme-payments", "--lang", "go");

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.Equal(message + "\n", run.Errors);
    }

    [Theory]
    [InlineData(new[] { "client", "generate", "--lang", "csharp" }, "Missing required parameter: '<api>'")]
    [InlineData(new[] { "client", "generate", "acme-payments" }, "Missing required option: '--lang=<language>'")]
    [InlineData(new[] { "client", "generate", "acme-payments", "acme-ledger", "--lang", "csharp" }, "Unmatched argument at index 3: 'acme-ledger'")]
    public async Task A_command_line_it_does_not_accept_ends_with_the_usage_code(string[] arguments, string reason)
    {
        var run = await CliRun.Of(arguments);

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.StartsWith(reason + "\nUsage: foundry client generate ", run.Errors, StringComparison.Ordinal);
    }

    // AC-05, FR-411: the packages the « SDK » tab lists, and those the command line gives in Python and in Java, are those the pinned Kiota itself lists, run without any contract.
    [Theory]
    [InlineData("csharp")]
    [InlineData("python")]
    [InlineData("java")]
    public async Task The_packages_listed_are_those_the_pinned_Kiota_lists_without_any_contract(string language)
    {
        var token = TestContext.Current.CancellationToken;
        var info = await ProcessRun.Of(Kiota(), ["info", "-l", language, "--json"], repository.FullName, TimeSpan.FromMinutes(1), token);
        Assert.True(info.ExitCode == 0, info.Output);
        using var listed = JsonDocument.Parse(info.Output[info.Output.IndexOf('{', StringComparison.Ordinal)..]);

        var expected = listed.RootElement.GetProperty("dependencies").EnumerateArray()
            .Select(dependency => (dependency.GetProperty("name").GetString(), dependency.GetProperty("version").GetString()));
        Assert.Equal(expected, new PinnedKiota().PackagesOf(ClientLanguage.Of(language)).Select(package => ((string?)package.Name, (string?)package.Version)));
    }

    private async Task<ClientHost> StartedAsync(CancellationToken token)
    {
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        var host = new ClientHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        host.UseKestrel(0);
        host.StartServer();
        await host.ServeAsync(token);
        return host;
    }

    /// <summary>The checkout-service project: the generated code, the packages the « SDK » tab lists, a call with no address.</summary>
    private Task<ProcessRun> PublishAsync(CancellationToken token) =>
        AotClientProject.PublishAsync(repository.FullName, "checkout-service", """
            using AcmePayments;
            using AcmePayments.Models;
            using Microsoft.Kiota.Abstractions.Authentication;
            using Microsoft.Kiota.Bundle;
            using Microsoft.Kiota.Http.HttpClientLibrary;

            // No address given: the client aims at the first server of the contract, the mock of acme-payments.
            var status = new StatusRecorder();
            var handlers = KiotaClientFactory.CreateDefaultHandlers();
            handlers.Add(status);
            var client = new AcmePaymentsClient(new DefaultRequestAdapter(new AnonymousAuthenticationProvider(), httpClient: KiotaClientFactory.Create(handlers)));
            var refund = await client.Payments["pay_31Fz9c"].Refunds.PostAsync(new RefundRequest
            {
                Amount = 2500,
                Currency = "EUR",
                Reason = RefundRequest_reason.CUSTOMER_REQUEST,
            });
            Console.WriteLine($"{status.Status} {refund?.RefundId} {refund?.Status}");

            internal sealed class StatusRecorder : DelegatingHandler
            {
                public int Status { get; private set; }

                protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
                {
                    var response = await base.SendAsync(request, cancellationToken);
                    Status = (int)response.StatusCode;
                    return response;
                }
            }
            """, token);

    /// <summary>The operations of the client: each request builder's methods that send a request, counted once whatever the target framework.</summary>
    internal static int Operations(string generated) =>
        Directory.EnumerateFiles(generated, "*RequestBuilder.cs", SearchOption.AllDirectories)
            .SelectMany(file => File.ReadAllLines(file)
                .Select(line => line.Trim())
                .Where(line => line.StartsWith("public async Task", StringComparison.Ordinal))
                .Select(line => file + " " + line[..line.IndexOf('(', StringComparison.Ordinal)].Split(' ')[^1]))
            .Distinct(StringComparer.Ordinal)
            .Count();

    private string MockHost() => infrastructure.Microcks.GetHttpEndpoint().Authority;

    /// <summary>The contract of an API that answers an object with an <c>id</c> at each of these paths.</summary>
    internal static string ContractOf(string api, string[] paths) =>
        JsonSerializer.Serialize(new
        {
            openapi = "3.0.3",
            info = new { title = api, version = "1.0.0" },
            servers = new[] { new { url = "http://127.0.0.1:9" } },
            paths = paths.ToDictionary(path => path, path => new
            {
                parameters = path.Contains("{id}", StringComparison.Ordinal) ? new[] { new Dictionary<string, object> { ["name"] = "id", ["in"] = "path", ["required"] = true, ["schema"] = new { type = "string" } } } : [],
                get = new { responses = new Dictionary<string, object> { ["200"] = new { description = "ok", content = new Dictionary<string, object> { ["application/json"] = new { schema = new { type = "object", properties = new { id = new { type = "string" } } } } } } } },
            }),
        });

    internal static string Pinned() => new PinnedKiota().Generator().Version.Value;

    internal static string MachinePath() => Environment.GetEnvironmentVariable("PATH") ?? string.Empty;

    /// <summary>The Kiota of the PATH of the machine.</summary>
    internal static string Kiota() =>
        MachinePath().Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).Select(directory => Path.Combine(directory, "kiota")).FirstOrDefault(File.Exists)
            ?? throw new InvalidOperationException("Kiota " + Pinned() + " must be in the PATH: dotnet tool install --global Microsoft.OpenApi.Kiota --version " + Pinned());

    /// <summary>A <c>kiota</c> in the PATH of the run that answers this version, and runs this line when asked to generate.</summary>
    private void FakeKiota(string version, string generation = "")
    {
        var kiota = Path.Combine(tools.FullName, "kiota");
        File.WriteAllText(kiota, "#!/bin/sh\nif [ \"$1\" = \"--version\" ]; then echo '" + version + "'; exit 0; fi\n" + generation + "\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(kiota, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    internal static Dictionary<string, string> Variables(string foundry, string path) =>
        new() { ["LANG"] = "en_US.UTF-8", ["FOUNDRY_URL"] = foundry, ["PATH"] = path };

    internal static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    /// <summary>The host Karim's command line asks, signed in as checkout-team, reading the shared Microcks.</summary>
    internal class ClientHost(string microcks) : FoundryHost
    {
        /// <summary>The address of the port the system gave the host: a port chosen beforehand may be taken by the time the host starts.</summary>
        public string Address => ClientOptions.BaseAddress.ToString();

        protected override string? Groups => "checkout-team";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.catalogue.projection-interval"] = "PT0S",
        };

        /// <summary>One pass of the catalogue, then each API of it no team owns assigned to payments-team: a client is written for an owned API only.</summary>
        internal async Task ServeAsync(CancellationToken token)
        {
            await Services.GetRequiredService<ProjectCatalogueUseCase>().HandleAsync(new ProjectCatalogueCommand(PassId.New()), token);
            var kept = await Services.GetRequiredService<IKeptCatalogueGateway>().ReadAsync(token);
            foreach (var api in kept!.Entries.Unowned())
            {
                await Services.GetRequiredService<IAssignmentJournalGateway>().RecordAsync(
                    new ApiAssignmentDecisionId(Guid.NewGuid()),
                    (held, _) => Task.FromResult(held.Assign(new ApiAssignment(api, new TeamSpaceId("payments-team")), [], PartnersRead.None, new ApiAssignmentTrace("Nadia", DateTimeOffset.UnixEpoch))),
                    token);
            }
        }
    }
}

/// <summary>One run of a process: its exit code and what it wrote on its outputs, bounded in time.</summary>
internal sealed record ProcessRun(int ExitCode, string Output)
{
    public static async Task<ProcessRun> Of(string program, string[] arguments, string directory, TimeSpan timeout, CancellationToken cancellation)
    {
        var start = new ProcessStartInfo(program) { WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        arguments.ToList().ForEach(start.ArgumentList.Add);
        using var process = Process.Start(start)!;
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        bounded.CancelAfter(timeout);
        var output = process.StandardOutput.ReadToEndAsync(bounded.Token);
        var errors = process.StandardError.ReadToEndAsync(bounded.Token);
        try
        {
            await process.WaitForExitAsync(bounded.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(true);
            throw;
        }
        var text = new StringBuilder(await output).Append(await errors).ToString();
        return new ProcessRun(process.ExitCode, text);
    }
}
