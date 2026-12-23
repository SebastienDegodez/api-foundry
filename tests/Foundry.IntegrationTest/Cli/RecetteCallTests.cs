using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Json.Schema;
using Microsoft.AspNetCore.Http;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry call … --target recette</c> (FR-502, NFR-04), run in a process of its own: the instance serves the page of
/// <c>refunds.get</c> and the address its team declared, the recette is a real HTTPS server. Whatever the recette answers,
/// no run of 4 characters of the secret is in what the command prints, on either output, nor in a file it leaves.
/// </summary>
public sealed class RecetteCallTests
{
    private const string Secret = "rct_9Xp2Lm7Q";
    private const string Expired = "rct_expired_41";
    private const string Variable = "FOUNDRY_RECETTE_SECRET_ACME_PAYMENTS";
    private const string Accepted = """{"refundId":"rf_7Hk2Qa","status":"ACCEPTED"}""";

    private static readonly string[] Refund = ["call", "acme-payments", "refunds.get", "rf_7Hk2Qa"];
    private static readonly string[] OnRecette = [.. Refund, "--target", "recette"];

    // AC-01, AC-03: the call goes to the declared address with the secret, and says that the answer is the recette's.
    [Fact]
    public async Task The_call_goes_to_the_declared_recette_with_the_secret_and_the_answer_names_it()
    {
        await using var recette = await RecetteServer.Answering(200, Accepted);
        using var foundry = Instance(recette.Address);

        var line = await CliProcess.In(Variables(foundry, recette), OnRecette);
        var json = await CliProcess.In(Variables(foundry, recette), [.. OnRecette, "--json"]);

        Assert.Equal((0, "200 · refundId rf_7Hk2Qa · status ACCEPTED (recette)\n", string.Empty), (line.ExitCode, line.Output, line.Errors));
        Assert.Equal((0, string.Empty), (json.ExitCode, json.Errors));
        var document = await PublishedAsync(json.Output);
        Assert.Equal(("recette", "success", 200, JsonValueKind.Null), (document.GetProperty("target").GetString(), document.GetProperty("outcome").GetString(), document.GetProperty("status").GetInt32(), document.GetProperty("notices").ValueKind));
        Assert.All([line, json], run => AssertTellsNothingOf(Secret, run));
        Assert.All(recette.Requests, sent => Assert.Equal(("GET /v2/refunds/rf_7Hk2Qa", "Bearer " + Secret), (sent.Line, sent.Headers["Authorization"])));
        Assert.Equal(2, recette.Requests.Count);
        // The secret is the recette's alone: the instance never sees it, nor does the recette see the person's token.
        Assert.DoesNotContain(foundry.Requests, asked => asked.Headers.Values.Any(value => value.Contains(Secret, StringComparison.Ordinal)));
        Assert.DoesNotContain(recette.Requests, sent => sent.Headers.Values.Any(value => value.Contains("jeton-de-karim", StringComparison.Ordinal)));
    }

    // AC-01, AC-02: the mock is the default, --target mock is the same call, and it never receives the secret.
    [Fact]
    public async Task Target_mock_is_the_default_and_never_receives_the_secret()
    {
        await using var recette = await RecetteServer.Answering(500, "{}");
        using var mock = new LocalAnswers(200, Accepted);
        using var foundry = Instance(recette.Address, mock.Address);

        var bare = await CliProcess.In(Variables(foundry, recette), Refund);
        var named = await CliProcess.In(Variables(foundry, recette), [.. Refund, "--target", "mock"]);

        Assert.Equal((0, "200 · refundId rf_7Hk2Qa · status ACCEPTED (mock)\n"), (bare.ExitCode, bare.Output));
        Assert.Equal(bare, named);
        Assert.Empty(recette.Requests);
        Assert.Equal(2, mock.Requests.Count);
        Assert.DoesNotContain(mock.Requests, sent => sent.Headers.Values.Any(value => value.Contains(Secret, StringComparison.Ordinal)));
    }

    // AC-02: any other target is refused, nobody being asked anything, and what was typed is not repeated.
    [Theory]
    [InlineData("production")]
    [InlineData("https://api.acme-payments.example/v2")]
    [InlineData("https://recette.acme-payments.example/v2")]
    [InlineData("")]
    [InlineData("Recette")]
    [InlineData("rct_9Xp2Lm7Q")]
    [InlineData("\u001b[2Jx")]
    public async Task Any_other_target_is_refused_and_nothing_is_called(string target)
    {
        await using var recette = await RecetteServer.Answering(200, Accepted);
        using var mock = new LocalAnswers(200, Accepted);
        using var foundry = Instance(recette.Address, mock.Address);
        const string refusal = "foundry call has two targets only, mock (the default) and recette: nothing was sent";

        var line = await CliProcess.In(Variables(foundry, recette), [.. Refund, "--target", target]);
        var json = await CliProcess.In(Variables(foundry, recette), [.. Refund, "--target=" + target, "--json"]);
        var list = await CliProcess.In(Variables(foundry, recette), "call", "acme-payments", "--target", target);

        Assert.Equal((1, string.Empty, refusal + "\n"), (line.ExitCode, line.Output, line.Errors));
        Assert.Equal((1, string.Empty, refusal + "\n"), (list.ExitCode, list.Output, list.Errors));
        Assert.Equal((1, string.Empty), (json.ExitCode, json.Errors));
        var document = await PublishedAsync(json.Output);
        Assert.Equal(("usage-error", "none", "call.target", refusal), (document.GetProperty("outcome").GetString(), document.GetProperty("target").GetString(),
            document.GetProperty("refusal").GetProperty("reason").GetString(), document.GetProperty("refusal").GetProperty("message").GetString()));
        Assert.Equal((0, 0, 0), (foundry.Requests.Count, mock.Requests.Count, recette.Requests.Count));
    }

    [Fact]
    public async Task In_french_the_refusal_names_the_two_targets()
    {
        var run = await CliProcess.In(new Dictionary<string, string> { ["LANG"] = "fr_FR.UTF-8" }, [.. Refund, "--target", "production"]);

        Assert.Equal((1, "seules les cibles mock (par défaut) et recette existent : rien n'a été envoyé\n"), (run.ExitCode, run.Errors));
    }

    // AC-02: the help names the two targets and no other, and where the secret goes.
    [Theory]
    [InlineData("en_US.UTF-8")]
    [InlineData("fr_FR.UTF-8")]
    public async Task The_help_lists_the_two_targets_alone_and_the_variable_of_the_secret(string locale)
    {
        var run = await CliProcess.In(new Dictionary<string, string> { ["LANG"] = locale }, "call", "--help");

        var help = string.Join(' ', run.Output.Split((char[])[' ', '\n'], StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains("--target=mock|recette", help, StringComparison.Ordinal);
        Assert.Contains("FOUNDRY_RECETTE_SECRET_<API>", help, StringComparison.Ordinal);
        Assert.DoesNotContain("production", help, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", help, StringComparison.Ordinal);
    }

    // Q2: without a secret, or with one no header carries or too short to be kept out of the outputs, nobody is asked anything.
    [Theory]
    [InlineData(null, "call.recetteSecretMissing", Variable + " is not set: put your access secret to the recette of acme-payments in this environment variable; nothing was sent")]
    [InlineData("", "call.recetteSecretMissing", Variable + " is not set: put your access secret to the recette of acme-payments in this environment variable; nothing was sent")]
    [InlineData("abc1234", "call.recetteSecretTooShort", "the secret in " + Variable + " is under 8 characters, too short to be kept out of what the command prints: nothing was sent")]
    [InlineData("rct 9Xp2Lm7Q", "call.recetteSecretNotSendable", "the secret in " + Variable + " holds a space or a character no header carries: nothing was sent")]
    [InlineData("rct_9Xp2\r\nX-Evil: 1", "call.recetteSecretNotSendable", "the secret in " + Variable + " holds a space or a character no header carries: nothing was sent")]
    [InlineData("rct_9Xp2é", "call.recetteSecretNotSendable", "the secret in " + Variable + " holds a space or a character no header carries: nothing was sent")]
    public async Task Without_a_secret_that_can_be_sent_the_call_is_refused_and_the_variable_named(string? secret, string reason, string refusal)
    {
        await using var recette = await RecetteServer.Answering(200, Accepted);
        using var foundry = Instance(recette.Address);
        var variables = Variables(foundry, recette, secret ?? string.Empty);
        if (secret is null)
        {
            variables.Remove(Variable);
        }

        var line = await CliProcess.In(variables, OnRecette);
        var json = await CliProcess.In(variables, [.. OnRecette, "--json"]);

        Assert.Equal((1, string.Empty, refusal + "\n"), (line.ExitCode, line.Output, line.Errors));
        var document = await PublishedAsync(json.Output);
        Assert.Equal((1, reason, "recette"), (json.ExitCode, document.GetProperty("refusal").GetProperty("reason").GetString(), document.GetProperty("target").GetString()));
        Assert.Equal((0, 0), (foundry.Requests.Count, recette.Requests.Count));
    }

    // AC-04: the declared 404 of the recette; AC-05: an access refused, whatever the body tells; each by the exit code of its outcome.
    [Theory]
    [InlineData(Secret, 404, """{"error":"none"}""", 2, "404 · error none (recette)\n")]
    [InlineData(Secret, 418, """{"error":"none"}""", 3, "response the contract does not declare · 418 · error none (recette)\n")]
    [InlineData(Expired, 401, """{"error":"no"}""", 2, "the recette refused the access: check the secret in " + Variable + " · 401 · error no (recette)\n")]
    [InlineData(Expired, 403, """{"error":"no"}""", 3, "response the contract does not declare · the recette refused the access: check the secret in " + Variable + " · 403 · error no (recette)\n")]
    [InlineData(Expired, 401, """{"error":"token expired"}""", 2, "the recette refused the access: check the secret in " + Variable + " · answer not shown, as it repeats a part of the secret · 401 (recette)\n")]
    [InlineData(Secret, 200, """{"sent":"\u0072ct\u005f9Xp2Lm7Q"}""", 0, "answer not shown, as it repeats a part of the secret · 200 (recette)\n")]
    [InlineData(Secret, 404, """{"code":"9Xp2","message":"m"}""", 2, "answer not shown, as it repeats a part of the secret · 404 (recette)\n")]
    [InlineData(Secret, 200, "<p>Lm7Q</p>", 0, "answer not shown, as it repeats a part of the secret · 200 (recette)\n")]
    [InlineData("ab.cd.ef.gh", 200, """{"ab":{"cd":{"ef":1}}}""", 0, "answer not shown, as it repeats a part of the secret · 200 (recette)\n")]
    public async Task Whatever_the_recette_answers_no_run_of_four_characters_of_the_secret_is_printed(string secret, int status, string body, int code, string expected)
    {
        await using var recette = await RecetteServer.Answering(status, body, "text/plain");
        using var foundry = Instance(recette.Address);

        var line = await CliProcess.In(Variables(foundry, recette, secret), OnRecette);
        var json = await CliProcess.In(Variables(foundry, recette, secret), [.. OnRecette, "--json"]);
        var french = await CliProcess.In(new Dictionary<string, string>(Variables(foundry, recette, secret)) { ["LANG"] = "fr_FR.UTF-8" }, OnRecette);

        Assert.Equal((code, expected, string.Empty), (line.ExitCode, line.Output, line.Errors));
        Assert.Equal((code, code), (json.ExitCode, french.ExitCode));
        await PublishedAsync(json.Output);
        Assert.All([line, json, french], run => AssertTellsNothingOf(secret, run));
    }

    // The recette sends back every header it received, in its body and in its media type.
    [Fact]
    public async Task A_recette_that_sends_the_request_back_gives_nothing_of_the_secret()
    {
        await using var recette = await RecetteServer.Answering(context =>
        {
            context.Response.ContentType = "text/" + context.Request.Headers.Authorization.ToString().Split(' ')[1];
            return context.Response.WriteAsync("{}");
        });
        using var foundry = Instance(recette.Address);

        var json = await CliProcess.In(Variables(foundry, recette), [.. OnRecette, "--json"]);

        var document = await PublishedAsync(json.Output);
        Assert.Equal(("RecetteAnswerWithheld", JsonValueKind.Null, string.Empty), (document.GetProperty("notices")[0].GetProperty("reason").GetString(), document.GetProperty("body").ValueKind, document.GetProperty("mediaType").GetString()));
        AssertTellsNothingOf(Secret, json);
    }

    // The secret follows no redirect, even to the same host.
    [Fact]
    public async Task A_redirect_is_an_answer_and_the_secret_does_not_follow_it()
    {
        await using var elsewhere = await RecetteServer.Answering(200, Accepted);
        await using var recette = await RecetteServer.Answering(context =>
        {
            context.Response.Redirect(elsewhere.Address);
            return Task.CompletedTask;
        });
        using var foundry = Instance(recette.Address);

        var run = await CliProcess.In(Variables(foundry, recette), OnRecette);

        Assert.Equal((3, "response the contract does not declare · 302 (recette)\n"), (run.ExitCode, run.Output));
        Assert.Empty(elsewhere.Requests);
    }

    // Through the proxy of the person, the secret is inside the TLS exchange: the proxy reads the name of the host alone.
    [Fact]
    public async Task A_proxy_never_reads_the_secret()
    {
        using var proxy = new TcpListener(IPAddress.Loopback, 0);
        proxy.Start();
        var read = Task.Run(async () =>
        {
            using var client = await proxy.AcceptTcpClientAsync(TestContext.Current.CancellationToken);
            var buffer = new byte[8192];
            var count = await client.GetStream().ReadAsync(buffer, TestContext.Current.CancellationToken);
            await client.GetStream().WriteAsync("HTTP/1.1 502 Bad Gateway\r\nContent-Length: 0\r\n\r\n"u8.ToArray(), TestContext.Current.CancellationToken);
            return Encoding.ASCII.GetString(buffer, 0, count);
        }, TestContext.Current.CancellationToken);
        using var foundry = Instance("https://recette.acme-payments.example/v2");
        var variables = new Dictionary<string, string>(Variables(foundry, null)) { ["HTTPS_PROXY"] = "http://" + proxy.LocalEndpoint };

        var run = await CliProcess.In(variables, OnRecette);

        Assert.StartsWith("CONNECT recette.acme-payments.example:443 HTTP/1.1", await read, StringComparison.Ordinal);
        AssertNoRunOf(Secret, await read);
        Assert.Equal((3, "the recette does not answer: its address may be wrong or out of reach from this machine\n"), (run.ExitCode, run.Errors));
    }

    [Fact]
    public async Task A_recette_out_of_reach_or_whose_certificate_is_not_trusted_is_told_apart()
    {
        await using var recette = await RecetteServer.Answering(200, Accepted);
        using var untrusted = Instance(recette.Address);
        using var closed = Instance("https://localhost:" + ClientGenerateTests.FreePort() + "/v2");
        var strangers = Variables(untrusted, null);

        var doubtful = await CliProcess.In(strangers, OnRecette);
        var absent = await CliProcess.In(Variables(closed, null), OnRecette);

        Assert.Equal((3, string.Empty, "no secure connection to the recette: this machine does not trust its certificate, or it speaks no TLS; the secret was not sent\n"), (doubtful.ExitCode, doubtful.Output, doubtful.Errors));
        Assert.Equal((3, string.Empty, "the recette does not answer: its address may be wrong or out of reach from this machine\n"), (absent.ExitCode, absent.Output, absent.Errors));
        Assert.Empty(recette.Requests);
        Assert.All([doubtful, absent], run => AssertTellsNothingOf(Secret, run));
    }

    // What the catalogue does not say, or says that no secret may go to, stops the call before the recette.
    [Theory]
    [InlineData("null", """["http bearer"]""", 3, "the team that owns acme-payments has declared no recette for it: ask them to declare its address on the page of the API")]
    [InlineData("\"http://recette.acme.example/v2\"", """["http bearer"]""", 3, "the team that owns acme-payments has declared no recette for it: ask them to declare its address on the page of the API")]
    [InlineData("recette", "null", 3, "Foundry has not read yet how the contract of acme-payments gives access: nothing was sent. Try again after the next reading of the catalogue; if this lasts, Foundry cannot read that contract.")]
    [InlineData("recette", "missing", 3, "this Foundry instance is older than the command line and does not say how the contract of acme-payments gives access: nothing was sent. Update the instance.")]
    [InlineData("recette", "[]", 1, "the contract of acme-payments declares no access for this operation: the command cannot tell how to send your secret, nothing was sent")]
    [InlineData("recette", """["http basic","apiKey query \u001b[2Jk"]""", 1, """the contract of acme-payments asks for an access foundry call cannot give (http basic, apiKey query \u001B[2Jk): it sends a secret as a Bearer token or as an API key in a header, nothing was sent""")]
    public async Task What_the_catalogue_or_the_contract_does_not_allow_is_refused_before_the_recette(string address, string security, int code, string refusal)
    {
        await using var recette = await RecetteServer.Answering(200, Accepted);
        using var foundry = Instance(address == "recette" ? recette.Address : address, security: security);

        var run = await CliProcess.In(Variables(foundry, recette), OnRecette);

        Assert.Equal((code, string.Empty, refusal + "\n"), (run.ExitCode, run.Output, run.Errors));
        Assert.Empty(recette.Requests);
    }

    // Until --allow-write exists, foundry call only reads on a recette.
    [Fact]
    public async Task A_write_is_refused_before_the_recette_receives_anything()
    {
        await using var recette = await RecetteServer.Answering(200, Accepted);
        using var foundry = Instance(recette.Address, key: "POST /refunds/{refundId}");

        var run = await CliProcess.In(Variables(foundry, recette), OnRecette);

        Assert.Equal((1, string.Empty, "refunds.get writes (POST): foundry call only reads on the recette, nothing was sent\n"), (run.ExitCode, run.Output, run.Errors));
        Assert.Empty(recette.Requests);
    }

    /// <summary>Nothing the command left tells a run of 4 characters of the secret, plain or as the texts of its document.</summary>
    private static void AssertTellsNothingOf(string secret, CliProcess run)
    {
        AssertNoRunOf(secret, run.Output + "\n" + run.Errors + "\n" + run.Files);
        AssertNoRunOf(secret, System.Text.RegularExpressions.Regex.Unescape(run.Output.Replace("\\\"", "\"", StringComparison.Ordinal)));
    }

    private static void AssertNoRunOf(string secret, string text) =>
        Assert.All(Enumerable.Range(0, secret.Length - 3).Select(start => secret.Substring(start, 4)), run => Assert.DoesNotContain(run, text, StringComparison.Ordinal));

    private static async Task<JsonElement> PublishedAsync(string document)
    {
        using var written = JsonDocument.Parse(document);
        var text = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Cli", "call-answer.v1.json"), TestContext.Current.CancellationToken);
        var schema = JsonSchema.FromText(text, new BuildOptions { SchemaRegistry = new SchemaRegistry() });
        Assert.True(schema.Evaluate(written.RootElement).IsValid, document);
        return written.RootElement.Clone();
    }

    private static Dictionary<string, string> Variables(LocalAnswers foundry, RecetteServer? trusted, string secret = Secret)
    {
        var variables = new Dictionary<string, string> { ["LANG"] = "en_US.UTF-8", ["FOUNDRY_URL"] = foundry.Address, ["FOUNDRY_TOKEN"] = "jeton-de-karim", [Variable] = secret };
        if (trusted is not null)
        {
            variables["SSL_CERT_FILE"] = trusted.CertificateFile;
        }
        return variables;
    }

    /// <summary>The instance: the page of <c>refunds.get</c>, which declares 200, 401 and 404, and the recette of its API.</summary>
    private static LocalAnswers Instance(string address, string mock = "http://127.0.0.1:9", string security = """["http bearer"]""", string key = "GET /refunds/{refundId}")
    {
        var accesses = security == "missing" ? string.Empty : "\"security\":" + security + ",";
        var page = $$$"""{"owner":{"kind":"team","teams":["payments-team"]},"mockUrl":{{{JsonSerializer.Serialize(mock + "/rest/acme-payments/2.3.0")}}},"operation":{"operation":"refunds.get","key":"{{{key}}}","responses":["200","401","404"],{{{accesses}}}"fields":[]}}""";
        var recette = """{"address":""" + (address is "null" || address.StartsWith('"') ? address : JsonSerializer.Serialize(address)) + ""","team":null,"decisions":[]}""";
        return new LocalAnswers(target => (200, target.EndsWith("/recette", StringComparison.Ordinal) ? recette : page));
    }
}
