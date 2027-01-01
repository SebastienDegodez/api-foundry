using System.IO.Compression;
using System.Text.Json;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry generate</c> in a pipeline (E1.6, E1.10; story « Le pipeline de Karim »), on the reference Order API 1.0 and the
/// real adapters (OpenAPI reader, generation, checks, archive): the coverage per operation printed, the checked files written
/// at their repository path or in a ZIP archive, exit code 0; a failed check names itself and writes nothing, exit code 2; a
/// command that cannot run says why, exit code 1 or 64. The scenarios are those of pipeline-generation.feature
/// (Foundry.UnitTest/PipelineGeneration), run here through the entry point.
/// </summary>
public sealed class GenerateCommandTests : IDisposable
{
    private static readonly string[] HelpOptions = ["--contract=<source>", "--out=files|zip", "--output-directory=<directory>", "--team-space=<folder>", "--technique=<code>", "--review-page-url=<url>", "--microcks-url=<url>"];

    private readonly string workspace = Directory.CreateTempSubdirectory("foundry-generate-").FullName;

    private readonly Lazy<string> teamSpace;

    public GenerateCommandTests() => teamSpace = new Lazy<string>(() => TeamSpaces.Karim(workspace));

    private string TeamSpace => teamSpace.Value;

    private string Output => Path.Combine(workspace, "build");

    // S1: Karim obtient la génération et le rapport de couverture par opération sans ouvrir l'IHM
    [Fact]
    public async Task Karims_pipeline_gets_the_coverage_per_operation_and_the_examples_file_at_its_repository_path()
    {
        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("order-api-1.0"), "--team-space", TeamSpace, "--output-directory", Output, "--language", "fr");

        Assert.True(run.ExitCode == 0, run.Described);
        var lines = run.Output.Split('\n').Select(line => line.Trim()).ToList();
        Assert.Equal("Order API 1.0", lines[0]);
        Assert.Contains("GET /orders : nominal", lines);
        Assert.Contains("POST /orders : nominal", lines);
        Assert.Contains("GET /orders/{id} : nominal, declared-error", lines);
        Assert.Contains("PUT /orders/{id} : nominal, declared-error", lines);
        Assert.Contains("DELETE /orders/{id} : nominal, declared-error", lines);
        Assert.Contains("POST /orders/{id}/cancel : nominal", lines);
        Assert.Contains(TeamSpaces.SummaryFrench, lines);
        Assert.Contains("APIExamples valides contre v1alpha1 : réussi", lines);
        var examples = Path.Combine(Output, "examples", "order-api-1.0.examples.yaml");
        Assert.Contains("kind: APIExamples", File.ReadAllText(examples), StringComparison.Ordinal);
        Assert.Contains("Écrit : " + examples, lines);
    }

    // pipeline-generation.feature S4 (#616 AC-06): the report reminds of the 404 the contract does not declare, none generated
    [Fact]
    public async Task The_report_lists_the_expected_error_the_contract_does_not_declare_and_generates_no_example_of_it()
    {
        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("customer-accounts-1.0"), "--team-space", TeamSpace, "--output-directory", Output, "--language", "fr");

        Assert.True(run.ExitCode == 0, run.Described);
        var lines = run.Output.Split('\n').Select(line => line.Trim()).ToList();
        Assert.Contains("GET /customers/by-siren/{siren} : 404 attendue, non déclarée", lines);
        Assert.Single(lines, line => line.Contains("non déclarée", StringComparison.Ordinal));
        // #626: the declared 400 is not generated either: its path parameter is a plain text, no request tells it apart.
        Assert.Contains(
            "GET /customers/by-siren/{siren} : réponse 400 non générée, inatteignable dans un mock : aucun négatif ne la distingue : son corps n'a aucune contrainte à violer, et sa requête nominale n'envoie ni paramètre de requête ni en-tête obligatoire à omettre (déduit, à relire)",
            lines);
        var examples = File.ReadAllText(Path.Combine(Output, "examples", "customer-accounts-1.0.examples.yaml"));
        Assert.DoesNotContain("404", examples, StringComparison.Ordinal);
    }

    // E1.11: the messages of an events API, with the report of what the mock would not send
    [Fact]
    public async Task The_messages_of_an_AsyncAPI_contract_get_their_examples_and_the_report_says_why_one_has_none()
    {
        var contract = OrdersEvents();

        var run = await CliRun.Of("generate", "--contract", contract, "--team-space", TeamSpace, "--output-directory", Output, "--language", "fr");

        Assert.True(run.ExitCode == 0, run.Described);
        var lines = run.Output.Split('\n').Select(line => line.Trim()).ToList();
        Assert.Contains("SUBSCRIBE orders/created : nominal, boundary-values", lines);
        Assert.Contains("SUBSCRIBE orders/{region}/closed : aucun exemple", lines);
        Assert.Contains("1/2 opérations avec un exemple de message nominal", lines);
        Assert.Contains("SUBSCRIBE orders/{region}/closed OrderClosed : message non généré : l'adresse du canal porte des paramètres, le mock de Microcks ne l'envoie pas", lines);
        Assert.Contains("Contrat valide : réussi", lines);
        Assert.Contains("eventMessage:", File.ReadAllText(Path.Combine(Output, "examples", "orders-events-1.0.0.examples.yaml")), StringComparison.Ordinal);
        Assert.DoesNotContain(lines, line => line.Contains("no-constraint", StringComparison.Ordinal) || line.Contains("avec une erreur", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_technique_without_meaning_for_a_message_is_a_usage_error_that_names_those_that_have_one()
    {
        var run = await CliRun.Of("generate", "--contract", OrdersEvents(), "--team-space", TeamSpace, "--output-directory", Output, "--technique", "declared-error");

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.Contains("declared-error does not apply to the messages of an events API: choose nominal, boundary-values or equivalence-partitions", run.Errors, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Output), "nothing is written");
    }

    // E1.11: the queries and the mutations of a GraphQL API, with the report of what the mock would never give
    [Fact]
    public async Task The_operations_of_a_GraphQL_schema_get_their_examples_and_the_report_says_how_the_mock_answers()
    {
        var report = Path.Combine(workspace, "report.json");

        var run = await CliRun.Of("generate", "--contract", FilmsGraph(), "--team-space", TeamSpace, "--output-directory", Output, "--language", "fr", "--report-json", report);

        Assert.True(run.ExitCode == 0, run.Described);
        var lines = run.Output.Split('\n').Select(line => line.Trim()).ToList();
        Assert.Contains("QUERY film : nominal", lines);
        Assert.Contains("QUERY films : nominal, equivalence-partitions", lines);
        Assert.Contains("SUBSCRIPTION added : aucun exemple", lines);
        Assert.Contains("2/3 opérations GraphQL avec un exemple nominal", lines);
        Assert.Contains("SUBSCRIPTION added : souscription sans exemple : le mock de Microcks ne la sert pas", lines);
        Assert.Contains(lines, line => line.StartsWith("QUERY films : quels que soient les arguments, le mock de Microcks donne toujours le premier exemple", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.StartsWith("QUERY film : quels", StringComparison.Ordinal) || line.Contains("avec une erreur", StringComparison.Ordinal) || line.Contains("attendue, non déclarée", StringComparison.Ordinal));
        Assert.Contains("Contrat valide : réussi", lines);
        var examples = await File.ReadAllTextAsync(Path.Combine(Output, "examples", "films-graph-1.0.0.examples.yaml"), TestContext.Current.CancellationToken);
        Assert.Contains("\noperations:\n  film:\n    nominal:\n", examples, StringComparison.Ordinal);
        Assert.DoesNotContain("QUERY", examples, StringComparison.Ordinal);
        using var written = JsonDocument.Parse(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken));
        Assert.Equal(["nominal", "equivalence-partitions"], written.RootElement.GetProperty("foundry").GetProperty("techniques").EnumerateArray().Select(technique => technique.GetString()));
        Assert.Equal(["QUERY film", "QUERY films", "SUBSCRIPTION added"], written.RootElement.GetProperty("operations").EnumerateArray().Select(operation => operation.GetProperty("key").GetString()));
    }

    // E1.11: the methods of a gRPC service, with the reason of the one that has no example
    [Fact]
    public async Task The_methods_of_a_gRPC_service_get_their_examples_and_the_report_says_which_has_none()
    {
        var run = await CliRun.Of("generate", "--contract", RefundsProto(), "--team-space", TeamSpace, "--output-directory", Output, "--language", "fr");

        Assert.True(run.ExitCode == 0, run.Described);
        var lines = run.Output.Split('\n').Select(line => line.Trim()).ToList();
        Assert.Contains("Create : nominal, equivalence-partitions", lines);
        Assert.Contains("Watch : aucun exemple", lines);
        Assert.Contains("1/2 méthodes gRPC avec un exemple nominal", lines);
        Assert.Contains("Watch : flux : aucun exemple n'est généré, car un exemple porte un seul message dans chaque sens et le mock de Microcks ne sert pas un flux en entier", lines);
        Assert.Contains("Contrat valide : réussi", lines);
        Assert.Equal(["acme.lab.v1.refunds-v1.examples.yaml", "acme.lab.v1.refunds-v1.metadata.yaml"], Directory.GetFiles(Path.Combine(Output, "examples")).Select(Path.GetFileName).Order());
    }

    // E1.11: one method that cannot be generated used to stop the whole command.
    [Fact]
    public async Task A_gRPC_method_that_returns_a_value_without_field_is_said_and_the_others_get_their_examples()
    {
        var contract = RefundsProto("import \"google/protobuf/wrappers.proto\"; service Tellers { rpc Tell (Held) returns (google.protobuf.StringValue); rpc Hold (Held) returns (Held); } message Held { int32 rank = 1; }");

        var run = await CliRun.Of("generate", "--contract", contract, "--team-space", TeamSpace, "--output-directory", Output, "--language", "fr");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Contains("Hold : nominal", run.Output, StringComparison.Ordinal);
        Assert.Contains("un de ses messages est une valeur sans champ (StringValue, BoolValue, Any…)", run.Output, StringComparison.Ordinal);
    }

    // Microcks imports neither: the command says it instead of a file the mock never reads.
    [Theory]
    [InlineData("syntax = \"proto2\"; package acme.lab.v1; service Refunds { rpc Create (Held) returns (Held); } message Held { optional int32 rank = 1; }", "syntax = \"proto3\"")]
    [InlineData("syntax = \"proto3\"; package acme.lab.v1; service Refunds { rpc Create (Held) returns (Held); } message Held { int32 a_b = 1; int32 aB = 2; }", ".proto")]
    public async Task A_proto_file_Microcks_would_not_import_is_refused_with_the_reason(string proto, string said)
    {
        var contract = Path.Combine(workspace, "refused.proto");
        await File.WriteAllTextAsync(contract, proto, TestContext.Current.CancellationToken);

        var run = await CliRun.Of("generate", "--contract", contract, "--team-space", TeamSpace, "--output-directory", Output);

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Contains(said, run.Errors, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Output), "nothing is written");
    }

    [Fact]
    public async Task A_technique_without_meaning_for_a_gRPC_method_is_a_usage_error_that_says_why()
    {
        var run = await CliRun.Of("generate", "--contract", RefundsProto(), "--team-space", TeamSpace, "--output-directory", Output, "--technique", "boundary-values");

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.Contains("boundary-values does not apply to the methods of a gRPC service", run.Errors, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Output), "nothing is written");
    }

    [Fact]
    public async Task A_technique_without_meaning_for_a_GraphQL_operation_is_a_usage_error_that_names_those_that_have_one()
    {
        var run = await CliRun.Of("generate", "--contract", FilmsGraph(), "--team-space", TeamSpace, "--output-directory", Output, "--technique", "declared-error");

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.Contains("declared-error does not apply to the operations of a GraphQL API: choose nominal, boundary-values or equivalence-partitions", run.Errors, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Output), "nothing is written");
    }

    [Fact]
    public async Task A_GraphQL_schema_that_does_not_name_its_api_is_refused_with_the_line_to_add()
    {
        var run = await CliRun.Of("generate", "--contract", FilmsGraph("type Query { film: Int }"), "--team-space", TeamSpace, "--output-directory", Output);

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Contains("add it the line \"# microcksId: name : version\"", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_GraphQL_schema_too_large_for_its_examples_to_be_checked_is_refused_with_the_limit()
    {
        var queries = string.Join(' ', Enumerable.Range(0, 11_000).Select(rank => "q" + rank + ": Int"));

        var run = await CliRun.Of("generate", "--contract", FilmsGraph("# microcksId: films-graph : 1.0.0\ntype Query { " + queries + " }"), "--team-space", TeamSpace, "--output-directory", Output);

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Contains("3145728", run.Errors, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Output), "nothing is written");
    }

    // For the calls as for GraphQL: a length no text has stopped the generation on an error.
    [Fact]
    public async Task A_length_no_example_holds_is_told_by_the_report()
    {
        var contract = Path.Combine(workspace, "codes.yaml");
        await File.WriteAllTextAsync(contract, """
            openapi: 3.0.3
            info: {title: codes, version: 1.0.0}
            paths:
              /codes:
                post:
                  requestBody: {content: {application/json: {schema: {type: object, properties: {code: {type: string, minLength: 2000000000}, short: {type: string, minLength: -1}}}}}}
                  responses: {'204': {description: Kept}}
            """, TestContext.Current.CancellationToken);

        var run = await CliRun.Of("generate", "--contract", contract, "--team-space", TeamSpace, "--output-directory", Output, "--technique", "boundary-values", "--language", "fr");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Contains("POST /codes code : valeur limite non générée : le contrat demande un texte de plus de 100 000 caractères", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_zip_holds_the_examples_at_their_repository_path()
    {
        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("order-api-1.0"), "--team-space", TeamSpace, "--out", "ZIP", "--output-directory", Output);

        Assert.True(run.ExitCode == 0, run.Described);
        var archive = Path.Combine(Output, "order-api-1.0-examples.zip");
        Assert.Contains("Written: " + archive, run.Output, StringComparison.Ordinal);
        using var zip = ZipFile.OpenRead(archive);
        Assert.NotNull(zip.GetEntry("examples/order-api-1.0.examples.yaml"));
        Assert.False(File.Exists(Path.Combine(Output, "examples", "order-api-1.0.examples.yaml")), "the zip is the only output");
    }

    [Fact]
    public async Task The_report_speaks_the_language_of_LANG_and_English_otherwise()
    {
        var arguments = new[] { "generate", "--contract", TeamSpaces.Contract("order-api-1.0"), "--team-space", TeamSpace, "--output-directory", Output };

        var french = await CliRun.In(CliRun.French, arguments);
        var english = await CliRun.Of(arguments);
        var option = await CliRun.In(CliRun.French, [.. arguments, "--lang", "en"]);

        Assert.Contains(TeamSpaces.SummaryFrench, french.Output, StringComparison.Ordinal);
        Assert.Contains(TeamSpaces.SummaryEnglish, english.Output, StringComparison.Ordinal);
        Assert.Contains(TeamSpaces.SummaryEnglish, option.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Only_the_techniques_asked_for_run()
    {
        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("order-api-1.0"), "--team-space", TeamSpace, "--output-directory", Output, "--technique", "nominal");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Contains("6/6 operations with a nominal, 0/6 with an error", run.Output, StringComparison.Ordinal);
    }

    // A flag does not fail the pipeline: a login API's password is only SecretSuspected
    [Fact]
    public async Task A_flagged_check_keeps_the_artefacts_valid()
    {
        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("login-api-1.0"), "--team-space", TeamSpace, "--output-directory", Output);

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Contains("No secret : flagged", run.Output, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(Output, "examples", "login-api-1.0.examples.yaml")), run.Described);
    }

    // #615: what no rank resolves is named, never dropped in silence; a run with nothing to complete or review (login-api,
    // which declares no error response) prints no such section
    [Fact]
    public async Task The_report_names_the_values_to_complete_or_review_and_still_writes_the_files()
    {
        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("claims-and-contracts"), "--team-space", TeamSpace, "--output-directory", Output, "--language", "fr");
        var complete = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("login-api-1.0"), "--team-space", TeamSpace, "--output-directory", Path.Combine(workspace, "login"));

        Assert.True(run.ExitCode == 0, run.Described);
        var lines = run.Output.Split('\n').Select(line => line.Trim()).ToList();
        Assert.Contains("Valeurs à compléter ou à relire", lines);
        Assert.Contains("GET /customers/{customerId}/open-items nominal : response.body.openClaims[0].type (valeur obligatoire à compléter)", lines);
        Assert.Contains("GET /customers/{customerId}/open-items nominal : response.body.openClaims[0].claimId (valeur générique à remplacer)", lines);
        Assert.Contains("GET /customers/{customerId}/open-items nominal : response.body.openClaims[0].litigation (valeur déduite du contrat, à relire)", lines);
        Assert.Contains("Corps conformes au contrat : signalé", lines);
        Assert.Contains("GET /customers/{customerId}/open-items nominal : corps hors de leur schéma (openClaims[0].type), à compléter ou corriger", lines);
        Assert.True(File.Exists(Path.Combine(Output, "examples", "claims-and-contracts-1.0.0.examples.yaml")), run.Described);
        Assert.DoesNotContain("Values to complete or review", complete.Output, StringComparison.Ordinal);
    }

    // Walking skeleton of S1_Karim obtient un corps Problem Details pour une erreur déclarée sans schéma (#625)
    [Fact]
    public async Task An_error_the_contract_declares_without_schema_answers_a_problem_details_body()
    {
        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("customer-errors-1.0"), "--team-space", TeamSpace, "--output-directory", Output, "--language", "fr");

        Assert.True(run.ExitCode == 0, run.Described);
        var examples = File.ReadAllText(Path.Combine(Output, "examples", "customer-errors-1.0.examples.yaml"));
        var notFound = examples[examples.IndexOf("declared-error-404:", StringComparison.Ordinal)..];
        Assert.Contains("mediaType: application/problem+json", notFound, StringComparison.Ordinal);
        Assert.Contains("instance: \"/customers/by-siren/unknown-siren-404\"", notFound, StringComparison.Ordinal);
    }

    // S2, on real data: the generated file copies the secret the contract holds
    [Fact]
    public async Task A_secret_copied_from_the_contract_fails_the_pipeline_naming_its_check_and_writes_nothing()
    {
        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("order-api-1.0-secret"), "--team-space", TeamSpace, "--output-directory", Output, "--language", "fr");

        Assert.True(run.ExitCode == 2, run.Described);
        Assert.Contains("Contrôle en échec : Absence de secret", run.Errors, StringComparison.Ordinal);
        Assert.Contains("Rien n'est écrit.", run.Errors, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Output), "nothing is written when a check fails");
    }

    public static TheoryData<string, string[], string> UsageErrors => new()
    {
        { "unknown option", ["--contract", "x.yaml", "--colour"], "Unknown option: '--colour'" },
        { "no contract", [], "Missing required option: '--contract=<source>'" },
        { "unknown output", ["--contract", "x.yaml", "--out", "tar"], "Invalid value for option '--out' (files|zip): expected one of [files, zip] (case-insensitive) but was 'tar'" },
        { "technique without value", ["--contract", "x.yaml", "--technique"], "Missing required parameter for option '--technique' (<code>)" },
        { "contract twice", ["--contract", "a", "--contract", "b"], "option '--contract' (<source>) should be specified only once" },
    };

    [Theory]
    [MemberData(nameof(UsageErrors))]
    public async Task A_command_line_the_CLI_does_not_accept_ends_with_the_usage_code_and_the_usage(string usage, string[] options, string message)
    {
        var run = await CliRun.Of(["generate", .. options]);

        Assert.True(run.ExitCode == 64, usage + ": " + run.Described);
        Assert.Contains(message, run.Errors, StringComparison.Ordinal);
        Assert.Contains("Usage: foundry generate", run.Errors, StringComparison.Ordinal);
        Assert.Equal(string.Empty, run.Output);
    }

    [Theory]
    [InlineData("git:payments/order-api/openapi.yaml", "contract source not supported: git:")]
    [InlineData("microcks:Order API", "microcks:<API name>:<version>")]
    public async Task A_contract_source_the_CLI_does_not_accept_ends_with_the_usage_code_and_its_reason_only(string contract, string message)
    {
        var run = await CliRun.Of("generate", "--contract", contract, "--team-space", TeamSpace);

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.Contains(message, run.Errors, StringComparison.Ordinal);
        Assert.DoesNotContain("Usage:", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_unknown_technique_is_a_usage_error()
    {
        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("order-api-1.0"), "--team-space", TeamSpace, "--technique", "pairwise");

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.Equal("unknown technique: pairwise\n", run.Errors);
    }

    [Theory]
    [InlineData("--review-page-url", "not a url")]
    [InlineData("--review-page-url", "foundry.example.com/review")]
    [InlineData("--microcks-url", "ftp://microcks:8080")]
    [InlineData("--microcks-url", "http://")]
    public async Task An_invalid_address_is_a_usage_error_checked_before_the_contract_is_read(string option, string address)
    {
        var run = await CliRun.Of("generate", "--contract", "missing.yaml", "--team-space", TeamSpace, option, address);

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.Equal(option + " needs an absolute http or https address, not: " + address + "\n", run.Errors);
    }

    [Fact]
    public async Task A_team_space_folder_not_named_after_a_team_space_is_a_usage_error()
    {
        var folder = Directory.CreateDirectory(Path.Combine(workspace, "Order API")).FullName;

        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("order-api-1.0"), "--team-space", folder);

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.Contains("must be named after its team space", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_team_space_is_the_working_directory_by_default()
    {
        var run = await CliRun.In(TeamSpace, CliRun.English, "generate", "--contract", TeamSpaces.Contract("order-api-1.0"), "--output-directory", "build");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.True(File.Exists(Path.Combine(TeamSpace, "build", "examples", "order-api-1.0.examples.yaml")), run.Described);
    }

    [Theory]
    [InlineData("missing.yaml", "file not readable")]
    [InlineData("microcks:Order API:1.0", "Microcks unavailable")]
    [InlineData("team-spaces/payments-team/.foundry/config.yaml", "only REST contracts")]
    public async Task A_generation_that_cannot_run_ends_with_code_one_and_writes_nothing(string contract, string message)
    {
        var run = await CliRun.Of("generate", "--contract", contract, "--team-space", TeamSpace, "--output-directory", Output);

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Contains(message, run.Errors, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Output), "nothing is written");
    }

    [Fact]
    public async Task A_team_space_without_seed_cannot_generate()
    {
        var seedless = Directory.CreateDirectory(Path.Combine(workspace, "seedless-team")).FullName;

        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("order-api-1.0"), "--team-space", seedless);

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Contains("seed missing", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_output_directory_that_cannot_be_created_ends_with_code_one()
    {
        var file = Path.Combine(workspace, "a-file");
        File.WriteAllText(file, "not a directory");

        var run = await CliRun.Of("generate", "--contract", TeamSpaces.Contract("order-api-1.0"), "--team-space", TeamSpace, "--output-directory", file);

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Contains("cannot write the file: ", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_help_ends_with_zero_and_lists_the_options_of_the_command()
    {
        var run = await CliRun.Of("generate", "--help");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.StartsWith("Usage: foundry generate", run.Output, StringComparison.Ordinal);
        Assert.All(
            HelpOptions,
            option => Assert.Contains(option, run.Output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_root_command_lists_generate_among_its_commands()
    {
        var run = await CliRun.Of();

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.StartsWith("Missing command: generate, review, audit,", run.Errors, StringComparison.Ordinal);
    }

    public void Dispose() => Directory.Delete(workspace, recursive: true);

    private string RefundsProto(string? service = null)
    {
        var file = Path.Combine(workspace, "refunds.proto");
        File.WriteAllText(file, service is not null ? "syntax = \"proto3\"; package acme.lab.v1; " + service : """
            syntax = "proto3";
            package acme.lab.v1;
            enum Reason { UNKNOWN = 0; LOST = 1; }
            message Refund { Reason reason = 1; }
            service Refunds { rpc Create (Refund) returns (Refund); rpc Watch (Refund) returns (stream Refund); }
            """);
        return file;
    }

    private string FilmsGraph(string? schema = null)
    {
        var file = Path.Combine(workspace, "films-graph.graphql");
        File.WriteAllText(file, schema ?? """
            # microcksId: films-graph : 1.0.0
            type Query { film(id: ID!): Film films(genre: Genre!): [Film!]! }
            type Subscription { added: Film }
            type Film { id: ID! genre: Genre }
            enum Genre { DRAMA COMEDY }
            """);
        return file;
    }

    private string OrdersEvents()
    {
        var file = Path.Combine(workspace, "orders-events.yaml");
        File.WriteAllText(file, """
            asyncapi: 2.6.0
            info: {title: orders-events, version: 1.0.0}
            channels:
              orders/created:
                subscribe: {message: {name: OrderCreated, payload: {type: object, required: [amount], properties: {amount: {type: integer, minimum: 1, maximum: 1000}}}}}
              orders/{region}/closed:
                parameters: {region: {schema: {type: string}}}
                subscribe: {message: {name: OrderClosed, payload: {type: object, properties: {id: {type: integer}}}}}
            """);
        return file;
    }
}
