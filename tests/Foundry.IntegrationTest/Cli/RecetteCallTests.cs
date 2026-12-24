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
    private const string Whole = "answer not shown: it repeats 4 characters in a row of the secret, perhaps by chance";
    private const string Values = "each *** hides a value or a name that repeats 4 characters in a row of the secret, perhaps by chance";
    private const string Unread = "answer not shown: it holds escaped text that cannot be read, which may be the secret";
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
    [InlineData(Expired, 401, """{"error":"token expired","id":7}""", 2, "the recette refused the access: check the secret in " + Variable + " · " + Values + " · 401 · error *** · id 7 (recette)\n")]
    [InlineData(Secret, 200, """{"sent":"\u0072ct\u005f9Xp2Lm7Q","ok":true}""", 0, Values + " · 200 · sent *** · ok true (recette)\n")]
    [InlineData(Secret, 404, """{"code":"9Xp2","message":"m"}""", 2, Values + " · 404 *** · m (recette)\n")]
    [InlineData(Secret, 200, "<p>Lm7Q</p>", 0, Whole + " · 200 (recette)\n")]
    [InlineData("ab.cd.ef.gh", 200, """{"ab":{"cd":{"ef":1}}}""", 0, Values + " · 200 · ab.***.ef 1 (recette)\n")]
    // A text that cannot be decoded hides none of the others: neither a value, nor a name, nor what is no JSON or is nested too deep.
    [InlineData(Secret, 404, """{"x":"\ud800","message":"\u0072\u0063\u0074\u005f\u0039\u0058\u0070\u0032"}""", 2, Unread + " · 404 (recette)\n")]
    [InlineData(Secret, 200, """{"\udc00":1,"at":"\u0072\u0063\u0074\u005f"}""", 0, Unread + " · 200 (recette)\n")]
    [InlineData(Secret, 200, """f({"at":"\u0072\u0063\u0074\u005f"})""", 0, Unread + " · 200 (recette)\n")]
    [InlineData(Secret, 200, "deep", 0, Unread + " · 200 (recette)\n")]
    // What only the writing of the output makes: a path, a count, an escape, the punctuation of the document.
    [InlineData("zz[1000]zz", 200, "thousand", 0, Whole + " · 200 (recette)\n")]
    [InlineData("zzu001Bzz", 200, "{\"a\":\"\\u001b\"}", 0, Whole + " · 200 (recette)\n")]
    public async Task Whatever_the_recette_answers_no_run_of_four_characters_of_the_secret_is_printed(string secret, int status, string body, int code, string expected)
    {
        await using var recette = await RecetteServer.Answering(status, body switch
        {
            "deep" => string.Concat(Enumerable.Repeat("[", 65)) + "\"\\u0072\\u0063\\u0074\\u005f\"" + string.Concat(Enumerable.Repeat("]", 65)),
            "thousand" => "{\"a\":[" + string.Join(',', Enumerable.Repeat(1, 1000)) + "]}",
            _ => body,
        }, "text/plain");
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
            return context.Response.WriteAsync(JsonSerializer.Serialize(context.Request.Headers.ToDictionary(header => header.Key, header => header.Value.ToString())));
        });
        using var foundry = Instance(recette.Address);

        var json = await CliProcess.In(Variables(foundry, recette), [.. OnRecette, "--json"]);

        var document = await PublishedAsync(json.Output);
        Assert.Equal(("RecetteValuesWithheld", "***", "***"), (document.GetProperty("notices")[1].GetProperty("reason").GetString(),
            document.GetProperty("body").GetProperty("Authorization").GetString(), document.GetProperty("mediaType").GetString()));
        Assert.Equal("RecetteMediaTypeWithheld", document.GetProperty("notices")[0].GetProperty("reason").GetString());
        AssertTellsNothingOf(Secret, json);
    }

    // A secret that holds a common word costs the values that repeat it, never the whole answer; the media type is not on the line.
    [Theory]
    [InlineData("refund-karim-2026", Values + " · 200 · *** rf_1 · status ok · note *** (recette)\n", """{"***":"rf_1","status":"ok","note":"***"}""", "application/json", "RecetteValuesWithheld")]
    [InlineData("application-7Zk2Qa", "200 · refundId rf_1 · status ok · note a refund (recette)\n", """{"refundId":"rf_1","status":"ok","note":"a refund"}""", "***", "RecetteMediaTypeWithheld")]
    // The words of the command are its own: they withhold nothing.
    [InlineData("recette-notices-2026", "200 · refundId rf_1 · status ok · note a refund (recette)\n", """{"refundId":"rf_1","status":"ok","note":"a refund"}""", "application/json", null)]
    public async Task Only_what_repeats_the_secret_is_withheld_and_the_output_says_so(string secret, string expected, string body, string mediaType, string? notice)
    {
        await using var recette = await RecetteServer.Answering(200, """{"refundId":"rf_1","status":"ok","note":"a refund"}""");
        using var foundry = Instance(recette.Address);

        var line = await CliProcess.In(Variables(foundry, recette, secret), OnRecette);
        var json = await CliProcess.In(Variables(foundry, recette, secret), [.. OnRecette, "--json"]);

        Assert.Equal((0, expected), (line.ExitCode, line.Output));
        var document = await PublishedAsync(json.Output);
        Assert.Equal((body, mediaType), (document.GetProperty("body").GetRawText(), document.GetProperty("mediaType").GetString()));
        var notices = document.GetProperty("notices");
        Assert.Equal(notice, notices.ValueKind == JsonValueKind.Null ? null : Assert.Single(notices.EnumerateArray()).GetProperty("reason").GetString());
    }

    // The document is searched as it is written: what no value holds, but its punctuation and its escapes make, withholds the answer.
    [Theory]
    [InlineData("zzx\":\"ybzz")]
    [InlineData("zzu002Bzz")]
    public async Task What_the_writing_of_the_document_makes_of_the_answer_is_searched_too(string secret)
    {
        await using var recette = await RecetteServer.Answering(200, """{"x":"yb","y":"+"}""");
        using var foundry = Instance(recette.Address);

        var line = await CliProcess.In(Variables(foundry, recette, secret), OnRecette);
        var json = await CliProcess.In(Variables(foundry, recette, secret), [.. OnRecette, "--json"]);

        Assert.Equal((0, "200 · x yb · y + (recette)\n"), (line.ExitCode, line.Output));
        var document = await PublishedAsync(json.Output);
        Assert.Equal((0, "RecetteAnswerWithheld", JsonValueKind.Null, 200), (json.ExitCode, Assert.Single(document.GetProperty("notices").EnumerateArray()).GetProperty("reason").GetString(),
            document.GetProperty("body").ValueKind, document.GetProperty("status").GetInt32()));
        AssertNoRunOf(secret, json.Output);
    }

    // Two APIs whose names lead to one variable: neither recette receives the secret of the other.
    [Fact]
    public async Task Two_APIs_that_share_the_variable_of_the_secret_are_both_named_and_nothing_is_sent()
    {
        await using var recette = await RecetteServer.Answering(200, Accepted);
        using var foundry = Instance(recette.Address, others: ["acme-orders", "acme.payments", "Acme-Payments"]);

        var run = await CliProcess.In(Variables(foundry, recette), OnRecette);

        Assert.Equal((1, string.Empty, "acme-payments and acme.payments, Acme-Payments read their secret from the same variable, " + Variable + ": nothing was sent, as the secret of one could reach the recette of another\n"),
            (run.ExitCode, run.Output, run.Errors));
        Assert.Empty(recette.Requests);
    }

    // The instance says where the secret goes: over plain HTTP, anyone on the way could say another address.
    [Fact]
    public async Task An_instance_over_plain_http_away_from_this_machine_is_not_asked_where_to_send_the_secret()
    {
        var variables = new Dictionary<string, string> { ["LANG"] = "en_US.UTF-8", ["FOUNDRY_URL"] = "http://foundry.acme.example", [Variable] = Secret };

        var run = await CliProcess.In(variables, OnRecette);

        Assert.Equal((1, "--target recette needs https to ask Foundry where to send your secret, not: http://foundry.acme.example\n"), (run.ExitCode, run.Errors));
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
    [Theory]
    [InlineData("http bearer")]
    [InlineData("apiKey header Authorization")]
    [InlineData("apiKey header X-Api-Key")]
    [InlineData("apiKey header Ocp-Apim-Subscription-Key")]
    public async Task A_proxy_never_reads_the_secret(string access)
    {
        var (run, read) = await ThroughProxyAsync(access);

        Assert.StartsWith("CONNECT recette.acme-payments.example:443 HTTP/1.1", read, StringComparison.Ordinal);
        AssertNoRunOf(Secret, read);
        Assert.Equal((3, "the recette does not answer: its address may be wrong or out of reach from this machine\n"), (run.ExitCode, run.Errors));
    }

    // A header that HTTP or a proxy reads for itself may leave the TLS exchange (User-Agent goes to the proxy) or be dropped: refused, no proxy asked.
    [Theory]
    [InlineData("User-Agent")]
    [InlineData("user-agent")]
    [InlineData("Proxy-Authorization")]
    [InlineData("Proxy-Api-Key")]
    [InlineData("Last-Modified")]
    [InlineData("Content-Encoding")]
    public async Task A_key_in_a_header_of_HTTP_itself_is_refused_before_anything_is_sent(string header)
    {
        var (run, read) = await ThroughProxyAsync("apiKey header " + header);

        Assert.Empty(read);
        Assert.Equal((1, string.Empty, "the contract of acme-payments asks for an access foundry call cannot give (apiKey header " + header + "): it sends a secret as a Bearer token or as an API key in a header that is not one of HTTP itself, nothing was sent\n"),
            (run.ExitCode, run.Output, run.Errors));
    }

    /// <summary>One call of a recette behind a proxy, and all the proxy read; empty when nobody reached it.</summary>
    private static async Task<(CliProcess Run, string Read)> ThroughProxyAsync(string access)
    {
        using var proxy = new TcpListener(IPAddress.Loopback, 0);
        proxy.Start();
        using var foundry = Instance("https://recette.acme-payments.example/v2", security: JsonSerializer.Serialize(new[] { access }));
        var running = CliProcess.In(new Dictionary<string, string>(Variables(foundry, null)) { ["HTTPS_PROXY"] = "http://" + proxy.LocalEndpoint }, OnRecette);
        using var over = new CancellationTokenSource();
        _ = running.ContinueWith(_ => over.Cancel(), TestContext.Current.CancellationToken, TaskContinuationOptions.None, TaskScheduler.Default);
        try
        {
            using var client = await proxy.AcceptTcpClientAsync(over.Token);
            var buffer = new byte[8192];
            var count = await client.GetStream().ReadAsync(buffer, TestContext.Current.CancellationToken);
            await client.GetStream().WriteAsync("HTTP/1.1 502 Bad Gateway\r\nContent-Length: 0\r\n\r\n"u8.ToArray(), TestContext.Current.CancellationToken);
            return (await running, Encoding.ASCII.GetString(buffer, 0, count));
        }
        catch (OperationCanceledException) when (over.IsCancellationRequested)
        {
            return (await running, string.Empty);
        }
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
    [InlineData("recette", """["http basic","apiKey query \u001b[2Jk"]""", 1, """the contract of acme-payments asks for an access foundry call cannot give (http basic, apiKey query \u001B[2Jk): it sends a secret as a Bearer token or as an API key in a header that is not one of HTTP itself, nothing was sent""")]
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
    private static LocalAnswers Instance(string address, string mock = "http://127.0.0.1:9", string security = """["http bearer"]""", string key = "GET /refunds/{refundId}", string[]? others = null)
    {
        var seen = JsonSerializer.Serialize(new { apis = (others ?? []).Append("acme-payments").Append("acme-payments-v2").Select(name => new { name, version = "2.3.0", protocol = "REST" }) });
        var accesses = security == "missing" ? string.Empty : "\"security\":" + security + ",";
        var page = $$$"""{"owner":{"kind":"team","teams":["payments-team"]},"mockUrl":{{{JsonSerializer.Serialize(mock + "/rest/acme-payments/2.3.0")}}},"operation":{"operation":"refunds.get","key":"{{{key}}}","responses":["200","401","404"],{{{accesses}}}"fields":[]}}""";
        var recette = """{"address":""" + (address is "null" || address.StartsWith('"') ? address : JsonSerializer.Serialize(address)) + ""","team":null,"decisions":[]}""";
        return new LocalAnswers(target => (200, target.EndsWith("/recette", StringComparison.Ordinal) ? recette : target.StartsWith("/api/portal/catalogue", StringComparison.Ordinal) ? seen : page));
    }
}
