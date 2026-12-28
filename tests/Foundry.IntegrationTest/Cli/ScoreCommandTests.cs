using Foundry.Cli;

namespace Foundry.IntegrationTest.Cli;

/// <summary><c>foundry score</c> (#1007): the points of a contract file, in lines or as one document, without an instance.</summary>
public sealed class ScoreCommandTests
{
    private static readonly string Contract = Path.Combine("..", "ContractScore", "claims-api-1.0.yaml");

    [Fact]
    public async Task It_prints_the_points_then_what_to_correct_with_its_places()
    {
        var run = await CliRun.Of("score", Contract);

        Assert.Equal((ExitCode.Valid, string.Empty), (run.ExitCode, run.Errors));
        Assert.StartsWith("""
            Agents: 67 / 149, 44%, Machine-readable
            Humans: 63 / 132, 47%, Basic
            To correct, what brings the most points first:
              Add 8 examples that match the contract (+10 agents, +20 humans)
                POST /claims › requestBody
                POST /claims/{claimId}/close › requestBody
                POST /claims › 201
                GET /claims/{claimId} › 200
                POST /claims/{claimId}/close › 200
                and 3 more

            """.ReplaceLineEndings("\n"), run.Output, StringComparison.Ordinal);
        Assert.Contains("\n  Accept an idempotency key on 1 creation (+5 agents)\n    POST /claims\n", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task It_speaks_the_language_of_the_person()
    {
        var run = await CliRun.In(CliRun.French, "score", Contract);

        Assert.StartsWith("Agents : 67 / 149, 44 %, Machine-readable\nHumains : 63 / 132, 47 %, Base\nÀ corriger, ce qui rapporte le plus de points d'abord :\n", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_contract_that_earns_everything_for_the_agents_says_what_keeps_its_status_lower()
    {
        var folder = Directory.CreateTempSubdirectory("foundry-score-");
        try
        {
            var text = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "ContractScore", "quotes-api-1.0.yaml"), TestContext.Current.CancellationToken);
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "whole.yaml"), text, TestContext.Current.CancellationToken);
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "clear.yaml"), text.Replace("url: https://", "url: http://", StringComparison.Ordinal), TestContext.Current.CancellationToken);

            var whole = await CliRun.In(folder.FullName, CliRun.English, "score", "whole.yaml");
            var clear = await CliRun.In(folder.FullName, CliRun.English, "score", "clear.yaml");

            Assert.Equal(2, whole.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
            Assert.Contains("\nA server is in clear http: “Machine-readable” at best for the agents, “Basic” for the humans.\nTo correct", clear.Output, StringComparison.Ordinal);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task The_document_is_the_published_one()
    {
        var run = await CliRun.Of("score", Contract, "--json");
        var document = await PublishedDocument.ReadAsync("contract-score", run.Output);

        Assert.Equal((ExitCode.Valid, string.Empty), (run.ExitCode, run.Errors));
        Assert.Equal(("machine-readable", 67, 63), (document.GetProperty("agents").GetProperty("status").GetString(), document.GetProperty("agents").GetProperty("earned").GetInt32(), document.GetProperty("humans").GetProperty("earned").GetInt32()));
        Assert.Equal(("conforming-examples", 8, 8), (document.GetProperty("improvements")[0].GetProperty("criterion").GetString(), document.GetProperty("improvements")[0].GetProperty("count").GetInt32(), document.GetProperty("improvements")[0].GetProperty("places").GetArrayLength()));
    }

    [Fact]
    public async Task What_is_too_heavy_for_an_agent_comes_last_with_what_lightens_it()
    {
        var run = await CliRun.In(CliRun.French, "score", Path.Combine(AppContext.BaseDirectory, "ContractScore", "shipments-api-1.0.yaml"));

        Assert.EndsWith("""
            Trop lourd pour un agent. Sans effet sur les points.
              Alléger les envois trop gros (1 opération)
                POST /shipments
                  3 champs, 6 niveaux
              Écrire le maximum de chaque liste (2 opérations)
                GET /carriers
                  Environ 20 tokens par ligne : 501 lignes dépassent 10 000 tokens. Écrire un maximum par page, par exemple 100.
                GET /shipments
                  Environ 10 tokens par ligne : 1 001 lignes dépassent 10 000 tokens. Écrire un maximum par page, par exemple 100.
              Abaisser le maximum des pages trop longues (1 opération)
                GET /parcels
                  Environ 25 tokens par ligne : 401 lignes dépassent 10 000 tokens. Le contrat permet 1 000 lignes : l'abaisser, par exemple à 100.

            """, run.Output.Replace('\u202f', ' ').Replace('\u00a0', ' '), StringComparison.Ordinal);
    }

    // A single integer of 1 token, a single row beyond every page, and more operations than the lines show.
    [Fact]
    public async Task The_lines_tell_a_row_too_long_by_itself_and_how_many_operations_are_left()
    {
        const string List = "{ get: { responses: { '200': { content: { application/json: { schema: { type: array, items: ROW } } } } } } }";
        var paths = Enumerable.Range(0, 6).Select(path => $"  /n{path}: " + List.Replace("ROW", "{ type: integer }", StringComparison.Ordinal))
            .Append("  /long: " + List.Replace("ROW", "{ type: string, example: " + new string('a', 40_000) + " }", StringComparison.Ordinal))
            .Append("  /bounded: " + List.Replace("array, items: ROW", "array, maxItems: 5, items: { type: string, example: " + new string('a', 40_000) + " }", StringComparison.Ordinal));
        var folder = Directory.CreateTempSubdirectory("foundry-score-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "contract.yaml"), "openapi: 3.0.3\ninfo: { title: a, version: '1' }\npaths:\n" + string.Join('\n', paths) + "\n", TestContext.Current.CancellationToken);

            var run = await CliRun.In(folder.FullName, CliRun.English, "score", "contract.yaml");

            Assert.Contains("GET /long\n      About 10,001 tokens per row: a single one exceeds 10,000 tokens. Remove fields from the row, then write its maximum.\n", run.Output, StringComparison.Ordinal);
            Assert.Contains("GET /n0\n      About 1 token per row: 10,001 rows exceed 10,000 tokens. Write a maximum per page, 100 for instance.\n", run.Output, StringComparison.Ordinal);
            Assert.Contains("GET /bounded\n      About 10,001 tokens per row: a single one exceeds 10,000 tokens. Remove fields from the row: a lower maximum is not enough.\n", run.Output, StringComparison.Ordinal);
            Assert.Contains("    and 2 more\n", run.Output, StringComparison.Ordinal);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task A_contract_of_events_is_scored_by_its_own_grid()
    {
        var run = await CliRun.Of("score", Path.Combine(AppContext.BaseDirectory, "ContractScore", "quotes-events-1.0.yaml"), "--json");
        var document = await PublishedDocument.ReadAsync("contract-score", run.Output);

        Assert.Equal((97, 79), (document.GetProperty("agents").GetProperty("earned").GetInt32(), document.GetProperty("humans").GetProperty("earned").GetInt32()));
    }

    [Theory]
    [InlineData("swagger: '2.0'", "the contract is neither an OpenAPI 3.x document nor an AsyncAPI 2.x or 3.x one, in YAML or JSON\n")]
    [InlineData("openapi: 3.0.3\ninfo: {}\ninfo: {}", "the contract is refused before being read: it writes the same key twice in one mapping (outside an example)\n")]
    [InlineData("openapi: 3.0.3\ninfo: { title: a, version: '1' }\npaths: { /a: { $ref: './a.yaml' } }", "the contract refers to ./a.yaml, another document, which Foundry never reads: bundle the contract into one file\n")]
    public async Task A_contract_that_cannot_be_read_has_no_points_and_the_reason_is_told(string text, string reason)
    {
        var folder = Directory.CreateTempSubdirectory("foundry-score-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "contract.yaml"), text, TestContext.Current.CancellationToken);

            var run = await CliRun.In(folder.FullName, CliRun.English, "score", "contract.yaml", "--json");

            Assert.Equal(new CliRun(ExitCode.Impossible, string.Empty, reason), run);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task A_command_without_contract_is_a_usage_error() => Assert.Equal(ExitCode.Usage, (await CliRun.Of("score")).ExitCode);

    [Fact]
    public async Task The_help_fits_a_terminal()
    {
        var run = await CliRun.Of("score", "--help");

        Assert.Equal(ExitCode.Valid, run.ExitCode);
        Assert.All(["<contract>", "--json", "--lang"], option => Assert.Contains(option, run.Output, StringComparison.Ordinal));
        Assert.All(run.Output.Split('\n'), line => Assert.True(line.Length <= 80, line));
    }
}
