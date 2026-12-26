using System.Text.Json;
using System.Text.RegularExpressions;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry client generate --contract &lt;file&gt;</c> (FR-401, FR-405, FR-410): the command line, run in a temporary
/// repository checkout-service that holds the contract of acme-payments, with no Foundry address, has the Kiota of the PATH
/// write the client. What the plan decides is proven by local-client-generation.feature.
/// </summary>
public sealed partial class LocalClientGenerateTests : IDisposable
{
    private const string Contract = "contracts/acme-payments.yaml";

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");

    public LocalClientGenerateTests() => Hold("2.3.0");

    public void Dispose() => repository.Delete(recursive: true);

    [Theory]
    [InlineData("csharp", "src/Generated/AcmePayments", "Its packages, as Kiota lists them: Microsoft.Kiota.")]
    [InlineData("python", "src/generated/acme_payments", "pip install microsoft-kiota-")]
    [InlineData("java", "src/main/java/generated/acmepayments", "(groupId:artifactId:version): com.microsoft.kiota:")]
    public async Task Karim_generates_the_client_from_his_contract_file_without_any_Foundry(string language, string folder, string packages)
    {
        var run = await RunAsync("client", "generate", "--contract", Contract, "--lang", language);

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.StartsWith("Kiota " + ClientGenerateTests.Pinned() + " wrote the client of acme-payments 2.3.0 in " + folder + "/ (AcmePaymentsClient).\n", run.Output, StringComparison.Ordinal);
        Assert.Contains(packages, run.Output, StringComparison.Ordinal);
        Assert.EndsWith("Its code calls https://payments.acme.internal/v2, the first server of the contract, unless you give another address (BaseUrl).\n", run.Output, StringComparison.Ordinal);
        Assert.Equal(14, Operations(folder));
        Assert.Contains("https://payments.acme.internal/v2", Client(folder), StringComparison.Ordinal);
        Assert.Contains("-2.3.0.openapi.yaml", Lock(folder).GetProperty("descriptionLocation").GetString(), StringComparison.Ordinal);
        Assert.Equal(["contracts", "src"], repository.EnumerateFileSystemInfos().Select(entry => entry.Name).Order());
    }

    [Fact]
    public async Task The_operations_of_the_lock_are_kept_when_the_file_moves_to_another_version()
    {
        const string Folder = "src/Generated/AcmePayments";
        var first = await RunAsync("client", "generate", "--contract", Contract, "--ops", "refunds.create", "--lang", "csharp");
        Assert.True(first.ExitCode == 0, first.Described);
        Hold("2.4.0");

        var second = await RunAsync("client", "generate", "--contract", Contract, "--lang", "csharp");

        Assert.True(second.ExitCode == 0, second.Described);
        Assert.Equal(1, ClientGenerateTests.Operations(Path.Combine(repository.FullName, Folder)));
        Assert.Equal("../AcmePayments-2.4.0.openapi.yaml", Lock(Folder).GetProperty("descriptionLocation").GetString());
    }

    [Fact]
    public async Task A_contract_in_JSON_without_an_address_is_generated_under_the_name_given_and_the_address_is_asked()
    {
        await File.WriteAllTextAsync(Path.Combine(repository.FullName, Contract), """
            {"openapi":"3.0.3","info":{"title":"Orders API (public)","version":"1.0.0"},"paths":{"/orders":{"get":{"operationId":"orders.list","responses":{"200":{"description":"ok"}}}}}}
            """, TestContext.Current.CancellationToken);

        var run = await RunAsync("client", "generate", "orders", "--contract", Contract, "--lang", "csharp");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Contains("wrote the client of orders 1.0.0 in src/Generated/Orders/ (OrdersClient).", run.Output, StringComparison.Ordinal);
        Assert.EndsWith("The contract gives no address its code can call: give the one of the API (BaseUrl) before the first call.\n", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_contract_whose_YAML_Kiota_cannot_read_as_written_is_still_generated()
    {
        await File.WriteAllTextAsync(Path.Combine(repository.FullName, Contract), """
            openapi: 3.1.0
            x-id: &id { id: { type: string } }
            info: { title: orders, version: 1.0.0 }
            servers: [{ url: https://orders.acme.test/v1, description: production }]
            paths:
              /orders:
                get:
                  operationId: orders.list
                  responses:
                    "200": { description: ok, content: { application/json: { schema: { $ref: "#/components/schemas/Order" } } } }
            components: { schemas: { Order: { type: object, properties: { <<: *id, name: { type: string } } } } }
            """, TestContext.Current.CancellationToken);

        var run = await RunAsync("client", "generate", "--contract", Contract, "--lang", "csharp");

        Assert.True(run.ExitCode == 0, run.Described);
        var order = await File.ReadAllTextAsync(Path.Combine(repository.FullName, "src/Generated/Orders/Models/Order.cs"), TestContext.Current.CancellationToken);
        Assert.Matches(@"public string\??\s+Id\b", order);
        Assert.Matches(@"public string\??\s+Name\b", order);
    }

    [Theory]
    [InlineData("missing.yaml", null, "file not readable or not writable: missing.yaml")]
    [InlineData(Contract, "hello", "the contract is not an OpenAPI 3.x contract with a title and a version: nothing was written")]
    [InlineData(Contract, "{openapi: 3.0.3, info: {title: a, version: '1'}, paths: {}, components: {schemas: {A: {properties: {externalValue: {$ref: './a.yaml'}}}}}}",
        "the contract refers to ./a.yaml, another document, which Foundry never reads: nothing was written. Bundle the contract into one file, then run the command again.")]
    [InlineData(Contract, "{openapi: 3.0.3, info: {title: a, version: '1'}, paths: {/a: {$ref: './a.yaml'}}}",
        "the contract refers to ./a.yaml, another document, which Foundry never reads: nothing was written. Bundle the contract into one file, then run the command again.")]
    public async Task A_contract_that_cannot_be_used_is_refused_and_nothing_is_written(string file, string? content, string refusal)
    {
        if (content is not null)
        {
            await File.WriteAllTextAsync(Path.Combine(repository.FullName, file), content, TestContext.Current.CancellationToken);
        }

        var run = await RunAsync("client", "generate", "--contract", file, "--lang", "csharp");

        Assert.Equal((1, refusal + "\n"), (run.ExitCode, run.Errors));
        Assert.False(Directory.Exists(Path.Combine(repository.FullName, "src")));
    }

    [Theory]
    [InlineData("--update")]
    [InlineData("--project")]
    [InlineData("--foundry-url=https://foundry.acme.test")]
    [InlineData("--team-space-id=checkout-team")]
    public async Task An_option_that_asks_an_instance_is_refused_before_the_file_is_read(string option)
    {
        var run = await RunAsync("client", "generate", "--contract", "missing.yaml", option, "--lang", "csharp");

        Assert.Equal((64, "--contract reads a file or an address, without a Foundry instance: run it without --update, --project, --foundry-url nor --team-space-id\n"), (run.ExitCode, run.Errors));
    }

    [Fact]
    public async Task The_client_from_the_address_of_a_contract_is_the_one_from_its_file()
    {
        Hold("2.3.0");
        var contract = await File.ReadAllTextAsync(Path.Combine(repository.FullName, Contract), TestContext.Current.CancellationToken);
        await RunAsync("client", "generate", "--contract", Contract, "--lang", "csharp");
        var fromFile = Generated();
        Directory.Delete(Path.Combine(repository.FullName, "src"), recursive: true);
        using var published = new LocalAnswers(200, contract, "application/yaml");

        var run = await RunAsync("client", "generate", "--contract", published.Address + "/acme-payments.yaml", "--lang", "csharp");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Equal(fromFile, Generated());
        Assert.Equal("GET /acme-payments.yaml", Assert.Single(published.Requests).Line);
    }

    [Fact]
    public async Task An_address_that_refuses_the_contract_is_told_by_its_host_alone_and_nothing_is_written()
    {
        using var closed = new LocalAnswers(401, "sign in");

        var run = await RunAsync("client", "generate", "--contract", closed.Address + "/acme-payments.yaml?token=s3cret", "--lang", "csharp");

        Assert.Equal((1, "127.0.0.1 answered 401 instead of the contract: nothing was written. The address must be readable without signing in; else download the contract and give the file.\n"), (run.ExitCode, run.Errors));
        Assert.False(Directory.Exists(Path.Combine(repository.FullName, "src")));
    }

    [Theory]
    [InlineData("http://contracts.acme.test/acme-payments.yaml")]
    [InlineData("https://karim:s3cret@contracts.acme.test/acme-payments.yaml")]
    [InlineData("https:")]
    [InlineData("microcks:acme-payments:2.3.0")]
    public async Task A_contract_that_is_neither_a_file_nor_an_https_address_is_refused(string contract)
    {
        var run = await RunAsync("client", "generate", "--contract", contract, "--lang", "csharp");

        Assert.Equal((64, "--contract takes the path of a file, or an https address without a user nor a password\n"), (run.ExitCode, run.Errors));
    }

    /// <summary>Every file generated, with its content.</summary>
    private SortedDictionary<string, string> Generated() =>
        new(Directory.EnumerateFiles(Path.Combine(repository.FullName, "src"), "*", SearchOption.AllDirectories).ToDictionary(file => file, File.ReadAllText), StringComparer.Ordinal);

    private Task<CliRun> RunAsync(params string[] arguments) =>
        CliRun.In(repository.FullName, new Dictionary<string, string> { ["LANG"] = "en_US.UTF-8", ["PATH"] = ClientGenerateTests.MachinePath() }, arguments);

    /// <summary>The contract of acme-payments at this version, in the file of the repository.</summary>
    private void Hold(string version)
    {
        repository.CreateSubdirectory("contracts");
        File.Copy(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-" + version + ".yaml"), Path.Combine(repository.FullName, Contract), overwrite: true);
    }

    /// <summary>The operations of the client: the methods named after a verb, once per file whatever their overloads.</summary>
    private int Operations(string folder) =>
        Directory.EnumerateFiles(Path.Combine(repository.FullName, folder), "*", SearchOption.AllDirectories)
            .Where(file => Path.GetFileName(file).Contains("request", StringComparison.OrdinalIgnoreCase))
            .SelectMany(file => Verb().Matches(File.ReadAllText(file)).Select(verb => file + " " + verb.Groups[1].Value.ToUpperInvariant()))
            .Distinct(StringComparer.Ordinal)
            .Count();

    [GeneratedRegex(@"^\s*(?:public async Task\S*|async def|public \S+) (get|post|put|patch|delete)(?:Async)?\(", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex Verb();

    /// <summary>The text of the class of the client, whatever the language.</summary>
    private string Client(string folder) =>
        File.ReadAllText(Directory.EnumerateFiles(Path.Combine(repository.FullName, folder)).Single(file => Path.GetFileNameWithoutExtension(file).Replace("_", string.Empty, StringComparison.Ordinal).Equals("acmepaymentsclient", StringComparison.OrdinalIgnoreCase)));

    private JsonElement Lock(string folder)
    {
        using var read = JsonDocument.Parse(File.ReadAllText(Path.Combine(repository.FullName, folder, "kiota-lock.json")));
        return read.RootElement.Clone();
    }
}
