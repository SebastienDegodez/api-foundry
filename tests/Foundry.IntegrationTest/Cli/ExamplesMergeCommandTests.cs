using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Cli;
using Json.Schema;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry generate --merge-into</c> and <c>--report-json</c> in the CI of a contracts repository laid out
/// <c>apis/&lt;api&gt;/&lt;api&gt;.examples.yaml</c> (story #624), on the contracts of the POC and the real adapters: the
/// new examples added to the API's examples file without changing a character of it, exit code 3 when nothing is new,
/// the report for a machine valid against its schema. The scenarios are those of examples-merge.feature
/// (Foundry.UnitTest/PipelineGeneration), run here through the entry point.
/// </summary>
public sealed class ExamplesMergeCommandTests : IDisposable
{
    private static readonly string Data = Path.Combine(CliRun.Workspace, "examples-merge");

    private readonly string workspace = Directory.CreateTempSubdirectory("foundry-merge-").FullName;

    private readonly Lazy<string> teamSpace;

    public ExamplesMergeCommandTests() => teamSpace = new Lazy<string>(() => TeamSpaces.Karim(workspace));

    private string TeamSpace => teamSpace.Value;

    // Walking skeleton of S1_Karim fusionne la génération sans écraser le nominal corrigé à la main
    [Fact]
    public async Task Karims_pipeline_adds_the_new_examples_to_the_apis_examples_file_without_changing_the_persons_one()
    {
        var api = Repository("customer-accounts-person-file", "customer-accounts");
        var target = Path.Combine(api, "customer-accounts.examples.yaml");
        var person = await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken);

        var run = await CliRun.Of("generate", "--contract", Path.Combine(api, "openapi.yaml"), "--team-space", TeamSpace, "--merge-into", target);

        Assert.True(run.ExitCode == 0, run.Described);
        var merged = await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken);
        Assert.StartsWith(person, merged, StringComparison.Ordinal);
        var added = merged[(person.Length - 1)..];
        Assert.Contains("\n    declared-error-404:\n", added, StringComparison.Ordinal);
        Assert.DoesNotContain("\n    nominal:\n", added, StringComparison.Ordinal);
        Assert.Contains("Written: " + target, run.Output, StringComparison.Ordinal);
    }

    // S3 (AC-03): nothing new, the file is not rewritten and exit code 3 says so
    [Fact]
    public async Task Nothing_new_leaves_the_file_as_it_is_with_exit_code_3()
    {
        var api = Repository("customer-accounts-person-file", "customer-accounts");
        var target = Path.Combine(api, "customer-accounts.examples.yaml");
        File.Copy(Path.Combine(Data, "toolkit-parity", "customer-accounts-person-file", "expected.examples.yaml"), target, overwrite: true);
        var before = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(target, before);

        var run = await CliRun.Of("generate", "--contract", Path.Combine(api, "openapi.yaml"), "--team-space", TeamSpace, "--merge-into", target);

        Assert.True(run.ExitCode == 3, run.Described);
        Assert.Equal(before, File.GetLastWriteTimeUtc(target));
        Assert.Contains("Nothing new: " + target + " is left as it is.", run.Output, StringComparison.Ordinal);
    }

    // E1.11 — the messages of an events API merge as the calls do: a message a person corrected is kept to the character, the
    // others are added to its operation, and a second run finds nothing new
    [Fact]
    public async Task The_new_messages_of_an_events_api_join_its_examples_file_without_changing_the_persons_one()
    {
        var api = Directory.CreateDirectory(Path.Combine(workspace, "apis", "orders-events")).FullName;
        var target = Path.Combine(api, "orders-events.examples.yaml");
        await File.WriteAllTextAsync(Path.Combine(api, "asyncapi.yaml"), """
            asyncapi: 2.6.0
            info: {title: orders-events, version: 1.0.0}
            channels:
              orders/created:
                subscribe: {message: {name: OrderCreated, payload: {type: object, required: [amount], properties: {amount: {type: integer, minimum: 1, maximum: 1000}}}}}
            """, TestContext.Current.CancellationToken);
        const string Person = """
            # Kept by Karim
            apiVersion: mocks.microcks.io/v1alpha1
            kind: APIExamples
            metadata:
              name: orders-events
              version: 1.0.0
            operations:
              SUBSCRIBE orders/created:
                OrderCreated nominal:
                  eventMessage:
                    payload: # the amount of the demonstration
                      amount: 250

            """;
        await File.WriteAllTextAsync(target, Person, TestContext.Current.CancellationToken);
        string[] merging = ["generate", "--contract", Path.Combine(api, "asyncapi.yaml"), "--team-space", TeamSpace, "--merge-into", target];

        var run = await CliRun.Of(merging);

        Assert.True(run.ExitCode == 0, run.Described);
        var merged = await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken);
        Assert.StartsWith(Person, merged, StringComparison.Ordinal);
        var added = merged[Person.Length..];
        Assert.StartsWith("    OrderCreated boundary.values amount 1:\n      eventMessage:\n", added, StringComparison.Ordinal);
        Assert.Contains("\n    OrderCreated boundary.values amount 1000:\n      eventMessage:\n", added, StringComparison.Ordinal);
        Assert.DoesNotContain("OrderCreated nominal", added, StringComparison.Ordinal);
        Assert.DoesNotContain("SUBSCRIBE", added, StringComparison.Ordinal);

        var again = await CliRun.Of(merging);

        Assert.True(again.ExitCode == 3, again.Described);
        Assert.Equal(merged, await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken));
    }

    // E1.11 — the examples of a GraphQL API merge as the calls do, under the name of the field Microcks attaches them to
    [Fact]
    public async Task The_new_examples_of_a_GraphQL_api_join_its_examples_file_without_changing_the_persons_one()
    {
        var api = Directory.CreateDirectory(Path.Combine(workspace, "apis", "films-graph")).FullName;
        var target = Path.Combine(api, "films-graph.examples.yaml");
        var contract = Path.Combine(api, "films-graph.graphql");
        await File.WriteAllTextAsync(contract, """
            # microcksId: films-graph : 1.0.0
            type Query { rated(stars: Int! = 3): Boolean! films(genre: Genre!): Boolean! }
            type Mutation { rate(stars: Int! = 4): Boolean! }
            enum Genre { DRAMA COMEDY }
            """, TestContext.Current.CancellationToken);
        const string Person = """
            # Kept by Karim
            apiVersion: mocks.microcks.io/v1alpha1
            kind: APIExamples
            metadata:
              name: films-graph
              version: 1.0.0
            operations:
              rate:
                nominal:
                  request:
                    body:
                      query: "mutation rate { rate(stars: 5) }" # the best mark
                  response:
                    body: {data: {rate: true}}
              films:
                nominal:
                  request:
                    body: {query: "query films { films(genre: DRAMA) }"}
                  response:
                    body: {data: {films: true}}

            """;
        await File.WriteAllTextAsync(target, Person, TestContext.Current.CancellationToken);
        string[] merging = ["generate", "--contract", contract, "--team-space", TeamSpace, "--merge-into", target];

        var run = await CliRun.Of(merging);

        Assert.True(run.ExitCode == 0, run.Described);
        var merged = await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken);
        Assert.StartsWith(Person, merged, StringComparison.Ordinal);
        var added = merged[Person.Length..];
        Assert.StartsWith("    equivalence.partitions genre COMEDY:\n      request:\n", added, StringComparison.Ordinal);
        Assert.Contains("\n  rated:\n    nominal:\n", added, StringComparison.Ordinal);
        Assert.DoesNotContain("rate:", added, StringComparison.Ordinal);
        Assert.DoesNotContain("QUERY", added, StringComparison.Ordinal);

        var again = await CliRun.Of(merging);

        Assert.True(again.ExitCode == 3, again.Described);
        Assert.Equal(merged, await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken));
    }

    // Written by hand, an example does not always tell it is of a mutation: its place in the file is still taken
    [Theory]
    [InlineData("")]
    [InlineData("      request: {body: {variables: {stars: 5}}}\n")]
    public async Task An_example_of_a_mutation_without_its_query_is_never_written_twice(string request)
    {
        var api = Directory.CreateDirectory(Path.Combine(workspace, "apis", "films-graph")).FullName;
        var target = Path.Combine(api, "films-graph.examples.yaml");
        var contract = Path.Combine(api, "films-graph.graphql");
        await File.WriteAllTextAsync(contract, "# microcksId: films-graph : 1.0.0\ntype Query { rated: Boolean! }\ntype Mutation { rate(stars: Int! = 4): Boolean! }\n", TestContext.Current.CancellationToken);
        var person = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata: {name: films-graph, version: 1.0.0}\noperations:\n  rate:\n    nominal: # by Karim\n"
            + request + "      response: {body: {data: {rate: true}}}\n";
        await File.WriteAllTextAsync(target, person, TestContext.Current.CancellationToken);

        var run = await CliRun.Of("generate", "--contract", contract, "--team-space", TeamSpace, "--merge-into", target);

        Assert.True(run.ExitCode == 0, run.Described);
        var merged = await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken);
        Assert.StartsWith(person + "  rated:\n    nominal:\n", merged, StringComparison.Ordinal);
        Assert.Equal(2, merged.Split("    nominal:").Length - 1);
    }

    // E1.11: the methods of a gRPC service are merged as the operations of a REST API, the dispatchers after the example a person corrected
    [Fact]
    public async Task The_examples_of_a_gRPC_service_are_merged_after_those_a_person_corrected()
    {
        var api = Directory.CreateDirectory(Path.Combine(workspace, "apis", "refunds")).FullName;
        var (target, report) = (Path.Combine(api, "refunds.examples.yaml"), Path.Combine(workspace, "report.json"));
        var contract = Path.Combine(api, "refunds.proto");
        await File.WriteAllTextAsync(contract, "syntax = \"proto3\"; package acme.lab.v1; service Refunds { rpc Create (Held) returns (Held); } message Held { string city = 1; Reason reason = 2; } enum Reason { DAMAGED = 0; LOST = 1; LATE = 2; }", TestContext.Current.CancellationToken);
        const string Person = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata: {name: acme.lab.v1.Refunds, version: v1}\noperations:\n  Create:\n    equivalence.partitions reason LOST: # by Karim\n      request: {body: {city: Metz, reason: DAMAGED}}\n      response: {body: {city: Metz}}\n";
        await File.WriteAllTextAsync(target, Person, TestContext.Current.CancellationToken);
        string[] arguments = ["generate", "--contract", contract, "--team-space", TeamSpace, "--merge-into", target, "--report-json", report];

        var run = await CliRun.Of(arguments);

        Assert.True(run.ExitCode == 0, run.Described);
        var merged = await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken);
        Assert.StartsWith(Person + "    nominal:\n", merged, StringComparison.Ordinal);
        Assert.Single(merged.Split('\n'), line => line.StartsWith("    equivalence.partitions reason LOST:", StringComparison.Ordinal));
        Assert.Contains("Metz", await File.ReadAllTextAsync(Path.Combine(api, "refunds.metadata.yaml"), TestContext.Current.CancellationToken), StringComparison.Ordinal);
        var operation = Assert.Single(JsonNode.Parse(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken))!["operations"]!.AsArray())!;
        Assert.Empty(operation["declaredStatuses"]!.AsArray());
        const string Corrected = "equivalence.partitions reason LOST";
        Assert.Equal([Corrected], operation["existingExamples"]!.AsArray().Select(name => (string)name!));
        Assert.Equal(["nominal", "equivalence.partitions reason LATE"], operation["newExamples"]!.AsArray().Select(name => (string)name!));
        Assert.Equal([Corrected], operation["skippedExamples"]!.AsArray().Select(skipped => (string)skipped!["name"]!));

        var again = await CliRun.Of(arguments);

        Assert.True(again.ExitCode == 3, again.Described);
        Assert.Equal(merged, await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken));
    }

    // S4 (AC-04) and S6 (AC-06) through the entry point: the file created, or merged into, is byte for byte the one merge-examples.py gives, header line of a new file included
    [Theory]
    [InlineData("claims-and-contracts-new-file", "claims-and-contracts")]
    [InlineData("pastry-person-file", "pastry")]
    public async Task The_merged_file_is_the_one_the_toolkit_gives(string state, string name)
    {
        var api = Repository(state, name);
        var target = Path.Combine(api, name + ".examples.yaml");

        var run = await CliRun.Of("generate", "--contract", Path.Combine(api, "openapi.yaml"), "--team-space", TeamSpace, "--merge-into", target);

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Equal(
            await File.ReadAllTextAsync(Path.Combine(Data, "toolkit-parity", state, "expected.examples.yaml"), TestContext.Current.CancellationToken),
            await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken));
    }

    // S5 (AC-05): the report for a machine, valid against the schema the command line publishes; the text report unchanged,
    // compared with the same merge into a twin of the API's folder without the report
    [Fact]
    public async Task The_json_report_follows_its_published_schema_and_leaves_the_text_report_unchanged()
    {
        var api = Repository("customer-accounts-person-file", "customer-accounts");
        var target = Path.Combine(api, "customer-accounts.examples.yaml");
        var report = Path.Combine(workspace, "out", "report.json");
        string[] arguments = ["generate", "--contract", Path.Combine(api, "openapi.yaml"), "--team-space", TeamSpace, "--output-directory", Path.Combine(workspace, "plain")];

        var twin = Path.Combine(Repository("customer-accounts-person-file", "customer-accounts", "twin"), "customer-accounts.examples.yaml");
        var plain = await CliRun.Of([.. arguments, "--merge-into", twin, "--technique", "nominal", "--technique", "declared-error"]);
        var run = await Run([.. arguments, "--merge-into", target, "--report-json", report, "--technique", "nominal", "--technique", "declared-error"], "1.2.3+0123abc");
        var schema = await Run(["generate", "--report-schema"], "1.2.3+0123abc");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Equal(Text(plain.Output.Replace(Path.Combine(workspace, "twin"), Path.Combine(workspace, "apis"), StringComparison.Ordinal)), Text(run.Output));
        Assert.True(schema.ExitCode == 0, schema.Described);
        Assert.Equal(await File.ReadAllTextAsync(Path.Combine(CliRun.Workspace, "examples-merge", "generate-report.v1.json"), TestContext.Current.CancellationToken), schema.Output);
        var json = JsonNode.Parse(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken))!;
        var verdict = JsonSchema.FromText(schema.Output, new BuildOptions { SchemaRegistry = new SchemaRegistry() }).Evaluate(JsonDocument.Parse(json.ToJsonString()).RootElement, new EvaluationOptions { OutputFormat = Json.Schema.OutputFormat.List });
        Assert.True(verdict.IsValid, json.ToJsonString());
        Assert.Equal(1, (int)json["schemaVersion"]!);
        Assert.Equal("0123abc", (string)json["foundry"]!["commit"]!);
        Assert.Equal(["nominal", "declared-error"], json["foundry"]!["techniques"]!.AsArray().Select(technique => (string)technique!));
        Assert.Equal(target, (string)json["mergeInto"]!);
        Assert.Equal([target], json["written"]!.AsArray().Select(file => (string)file!));
        var operation = Assert.Single(json["operations"]!.AsArray())!;
        Assert.Equal("GET /customers/by-siren/{siren}", (string)operation["key"]!);
        Assert.Equal(["200", "404"], operation["declaredStatuses"]!.AsArray().Select(status => (string)status!));
        Assert.Contains("nominal", operation["existingExamples"]!.AsArray().Select(name => (string)name!));
        Assert.Equal(["declared-error-404"], operation["newExamples"]!.AsArray().Select(name => (string)name!));
        Assert.Equal("nominal", (string)operation["skippedExamples"]![0]!["name"]!);
        Assert.Equal("already-named", (string)operation["skippedExamples"]![0]!["reason"]!);
        Assert.Equal(target, (string)operation["skippedExamples"]![0]!["file"]!);
        Assert.Contains(json["values"]!.AsArray(), value => (string)value!["reason"]! == "RequiredValueToComplete" && (string)value["path"]! == "response.body.name");
        Assert.Contains(json["checks"]!.AsArray(), check => (string)check!["check"]! == "bodies-conform" && (string)check["outcome"]! == "flagged" && check["findings"]!.AsArray().Count > 0);
    }

    // A check that fails writes nothing, but the report still says why
    [Fact]
    public async Task A_failed_check_merges_nothing_and_the_report_names_it()
    {
        var report = Path.Combine(workspace, "report.json");
        var target = Path.Combine(workspace, "apis", "order-api", "order-api.examples.yaml");

        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("order-api-1.0-secret"), "--team-space", TeamSpace, "--merge-into", target, "--report-json", report);

        Assert.True(run.ExitCode == 2, run.Described);
        Assert.False(File.Exists(target));
        var json = JsonNode.Parse(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken))!;
        Assert.Empty(json["written"]!.AsArray());
        Assert.Empty(json["operations"]!.AsArray());
        Assert.Contains(json["checks"]!.AsArray(), check => (string)check!["outcome"]! == "failed");
    }

    [Fact]
    public async Task Without_merge_the_report_counts_every_proposed_example_as_new()
    {
        var report = Path.Combine(workspace, "report.json");

        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("customer-accounts-1.0"), "--team-space", TeamSpace, "--output-directory", Path.Combine(workspace, "build"), "--report-json", report);

        Assert.True(run.ExitCode == 0, run.Described);
        var json = JsonNode.Parse(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken))!;
        Assert.Null(json["mergeInto"]);
        Assert.Equal([Path.Combine(workspace, "build", "examples", "customer-accounts-1.0.examples.yaml")], json["written"]!.AsArray().Select(file => (string)file!));
        var operation = Assert.Single(json["operations"]!.AsArray())!;
        Assert.Empty(operation["existingExamples"]!.AsArray());
        Assert.Equal(["nominal"], operation["newExamples"]!.AsArray().Select(name => (string)name!));
        var notGenerated = Assert.Single(operation["notGenerated"]!.AsArray())!;
        Assert.Equal(("400", "NoViolatedConstraint"), ((string)notGenerated["status"]!, (string)notGenerated["reason"]!));
        Assert.Equal(["nominal", "declared-error"], json["foundry"]!["techniques"]!.AsArray().Select(technique => (string)technique!));
        Assert.Contains(json["undeclaredErrors"]!.AsArray(), error => (string)error!["operation"]! == "GET /customers/by-siren/{siren}" && (string)error["status"]! == "404");
    }

    [Fact]
    public async Task A_file_the_text_merge_cannot_handle_is_refused_and_left_as_it_is()
    {
        var api = Repository("customer-accounts-person-file", "customer-accounts");
        var target = Path.Combine(api, "customer-accounts.examples.yaml");
        const string Flow = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata: {name: Customer accounts, version: \"1.0.0\"}\noperations: {\"GET /customers/by-siren/{siren}\": {nominal: {response: {status: \"200\"}}}}\n";
        await File.WriteAllTextAsync(target, Flow, TestContext.Current.CancellationToken);

        var run = await CliRun.Of("generate", "--contract", Path.Combine(api, "openapi.yaml"), "--team-space", TeamSpace, "--merge-into", target);

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Contains("cannot be merged as text", run.Errors, StringComparison.Ordinal);
        Assert.Equal(Flow, await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken));
    }

    // S7: a file naming another version of the API is not one of its files (Q3): the merge refuses it, never adds to it
    [Fact]
    public async Task A_file_naming_another_version_of_the_api_is_refused_and_left_as_it_is()
    {
        var api = Repository("customer-accounts-person-file", "customer-accounts");
        var target = Path.Combine(api, "customer-accounts.examples.yaml");
        var otherVersion = (await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken)).Replace("version: \"1.0.0\"", "version: \"2.0.0\"", StringComparison.Ordinal);
        await File.WriteAllTextAsync(target, otherVersion, TestContext.Current.CancellationToken);

        var run = await CliRun.Of("generate", "--contract", Path.Combine(api, "openapi.yaml"), "--team-space", TeamSpace, "--merge-into", target);

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Contains("naming the API and version of the contract", run.Errors, StringComparison.Ordinal);
        Assert.Equal(otherVersion, await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Merging_into_a_zip_archive_is_a_usage_error()
    {
        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("order-api-1.0"), "--team-space", TeamSpace, "--merge-into", Path.Combine(workspace, "x.examples.yaml"), "--out", "zip");

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.Contains("--merge-into adds the new examples to the examples file of the API", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_french_help_of_generate_shows_the_new_options_as_written()
    {
        var run = await CliRun.In(CliRun.French, "generate", "--help");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Contains("Le fichier d'exemples de l'API où ajouter", run.Output, StringComparison.Ordinal);
        Assert.Contains("puis s'arrête.", run.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("''", run.Output, StringComparison.Ordinal);
    }

    private static async Task<CliRun> Run(string[] arguments, string version)
    {
        using var output = new StringWriter();
        using var errors = new StringWriter();
        var exitCode = await FoundryCli.RunAsync(arguments, output, errors, CliRun.English, CliRun.Workspace, version, TestContext.Current.CancellationToken);
        return new CliRun(exitCode, output.ToString(), errors.ToString());
    }

    /// <summary>The lines of a text report but those that name the files written.</summary>
    private static string[] Text(string output) => [.. output.Split('\n').Where(line => !line.StartsWith("Written: ", StringComparison.Ordinal))];

    /// <summary>A copy of the API's folder of a case of the POC, with its contract: the folder of the API.</summary>
    private string Repository(string state, string name, string root = "apis")
    {
        var api = Path.Combine(workspace, root, name);
        Directory.CreateDirectory(api);
        var files = Path.Combine(Data, "toolkit-parity", state, name);
        foreach (var file in Directory.Exists(files) ? Directory.GetFiles(files) : [])
        {
            File.Copy(file, Path.Combine(api, Path.GetFileName(file)));
        }
        File.Copy(Path.Combine(Data, "apis", name, "openapi.yaml"), Path.Combine(api, "openapi.yaml"));
        return api;
    }

    public void Dispose() => Directory.Delete(workspace, recursive: true);
}
