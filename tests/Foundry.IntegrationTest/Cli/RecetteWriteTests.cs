using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Cli;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using static Foundry.IntegrationTest.Cli.RecetteCallTests;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>--allow-write</c> of <c>foundry call</c> (FR-506), run in a process of its own when a recette is to be trusted: without it, no operation the contract
/// declares otherwise than in GET or HEAD reaches the recette, a real HTTPS server that counts what it receives; with it, a write
/// is sent once, and one whose answer does not come whole is never told as not done.
/// </summary>
public sealed class RecetteWriteTests
{
    private const string Secret = "rct_9Xp2Lm7Q";
    private const string Variable = "FOUNDRY_RECETTE_SECRET_ACME_PAYMENTS";
    private const string Disabled = "Writing disabled outside the mock: add --allow-write to write on the recette\n";
    private const string Creating = """{"operation":"refunds.create","key":"POST /payments/{paymentId}/refunds","responses":["201","422"],"fields":[{"name":"paymentId","place":"path","required":true,"type":{"kind":"string"}},{"name":"amount","place":"body","required":true,"type":{"kind":"integer"}}]}""";
    private const string Searching = """{"operation":"payments.search","key":"POST /payments/search","responses":["200"],"fields":[]}""";
    private const string Reading = """{"operation":"refunds.get","key":"GET /refunds/{refundId}","responses":["200","404"],"fields":[]}""";
    private const string Deleting = """{"operation":"refunds.delete","key":"DELETE /refunds/{refundId}","responses":["204","404"],"fields":[]}""";

    private static readonly string[] Refund = ["call", "acme-payments", "refunds.create", "pay_7Hk2", "--amount", "2500"];
    private static readonly string[] RefundOnRecette = [.. Refund, "--target", "recette"];
    private static readonly string[] Allowed = [.. RefundOnRecette, "--allow-write"];

    // AC-01, AC-03: the refund and the search declared in POST, in the words of the story, as a line and as JSON.
    [Theory]
    [InlineData(Creating, "refunds.create pay_7Hk2 --amount 2500")]
    [InlineData(Searching, "payments.search")]
    [InlineData(Deleting, "refunds.delete rf_1")]
    [InlineData(Creating, "refunds.create pay_7Hk2 --amount 2500 --allow-write=false")]
    // The missing option is told before the arguments the contract refuses.
    [InlineData(Creating, "refunds.create")]
    public async Task Without_allow_write_a_write_is_refused_and_the_recette_receives_nothing(string operation, string typed)
    {
        await using var recette = await RecetteServer.Answering(200, "{}");
        using var foundry = Instance(recette.Address, operation: operation);
        string[] call = ["call", "acme-payments", .. typed.Split(' '), "--target", "recette"];

        var line = await CliRun.In(Variables(foundry, recette), call);
        var french = await CliRun.In(new Dictionary<string, string>(Variables(foundry, recette)) { ["LANG"] = "fr_FR.UTF-8" }, call);
        var json = await CliRun.In(Variables(foundry, recette), [.. call, "--json"]);

        Assert.Equal((1, string.Empty, Disabled), (line.ExitCode, line.Output, line.Errors));
        Assert.Equal((1, string.Empty, "Écriture désactivée hors mock : ajoutez --allow-write pour écrire sur la recette\n"), (french.ExitCode, french.Output, french.Errors));
        var document = await PublishedAsync(json.Output);
        Assert.Equal((1, "usage-error", "recette", "WriteOnRecetteRefused"), (json.ExitCode, document.GetProperty("outcome").GetString(), document.GetProperty("target").GetString(),
            document.GetProperty("refusal").GetProperty("reason").GetString()));
        Assert.Empty(recette.Requests);
    }

    // Nobody has to set a secret, nor the team to declare a recette, to be told that the option is missing.
    [Fact]
    public async Task The_missing_option_is_told_before_the_missing_secret_and_the_missing_recette()
    {
        using var foundry = Instance("null", operation: Creating);
        var variables = Variables(foundry, null);
        variables.Remove(Variable);

        var refused = await CliRun.In(variables, RefundOnRecette);
        var allowed = await CliRun.In(variables, Allowed);

        Assert.Equal((1, Disabled), (refused.ExitCode, refused.Errors));
        Assert.Equal((1, Variable + " is not set: put your access secret to the recette of acme-payments in this environment variable; nothing was sent\n"), (allowed.ExitCode, allowed.Errors));
        Assert.All(foundry.Requests, asked => Assert.Equal("GET /api/portal/apis/acme-payments/operations/refunds.create", asked.Line));
    }

    // AC-02: exactly one creation, with the body and the secret, and the refund created on the line.
    [Fact]
    public async Task With_allow_write_the_refund_is_sent_once_and_shown()
    {
        await using var recette = await RecetteServer.Answering(201, """{"refundId":"rf_9Pq4Lc","paymentId":"pay_7Hk2","amount":2500}""");
        using var foundry = Instance(recette.Address, operation: Creating);

        var run = await CliProcess.In(Variables(foundry, recette), Allowed);

        Assert.Equal((0, "201 · refundId rf_9Pq4Lc · paymentId pay_7Hk2 · amount 2500 (recette)\n", string.Empty), (run.ExitCode, run.Output, run.Errors));
        var sent = Assert.Single(recette.Requests);
        Assert.Equal(("POST /v2/payments/pay_7Hk2/refunds", """{"amount":2500}""", "application/json", "Bearer " + Secret), (sent.Line, sent.Body, sent.Headers["Content-Type"], sent.Headers["Authorization"]));
        AssertTellsNothingOf(Secret, run);
    }

    // AC-03, AC-04: a reading needs no option, a write on the mock neither, and the option changes nothing to them nor to the list.
    [Fact]
    public async Task On_a_reading_on_the_mock_and_on_the_list_the_option_changes_nothing()
    {
        await using var recette = await RecetteServer.Answering(200, """{"refundId":"ref_91Qz","amount":2500,"status":"ACCEPTED"}""");
        using var mock = new LocalAnswers(201, """{"refundId":"rf_7Hk2Qa","status":"ACCEPTED"}""");
        using var reading = Instance(recette.Address, operation: Reading);
        using var creating = Instance(recette.Address, mock.Address, operation: Creating);
        string[] read = ["call", "acme-payments", "refunds.get", "ref_91Qz", "--target", "recette"];

        Assert.All([await CliProcess.In(Variables(reading, recette), read), await CliProcess.In(Variables(reading, recette), [.. read, "--allow-write"])],
            run => Assert.Equal((0, "200 · refundId ref_91Qz · amount 2500 · status ACCEPTED (recette)\n", string.Empty), (run.ExitCode, run.Output, run.Errors)));
        Assert.All([await CliProcess.In(Variables(creating, recette), Refund), await CliProcess.In(Variables(creating, recette), [.. Refund, "--allow-write"])],
            run => Assert.Equal((0, "201 · refundId rf_7Hk2Qa · status ACCEPTED (mock)\n", string.Empty), (run.ExitCode, run.Output, run.Errors)));
        Assert.Equal((2, 2), (recette.Requests.Count, mock.Requests.Count));
    }

    [Theory]
    [InlineData(Deleting, "refunds.delete rf_1", 204, "", 0, "204 (recette)\n")]
    [InlineData(Creating, "refunds.create pay_7Hk2 --amount 2500", 422, """{"code":"AMOUNT_EXCEEDS_PAYMENT","message":"too much"}""", 2, "422 AMOUNT_EXCEEDS_PAYMENT · too much (recette)\n")]
    [InlineData(Creating, "refunds.create pay_7Hk2 --amount 2500", 503, "", 3, "response the contract does not declare · 503 (recette)\n")]
    public async Task The_answer_to_a_write_has_the_exit_code_of_a_reading_and_the_write_is_never_sent_again(string operation, string typed, int status, string body, int code, string expected)
    {
        await using var recette = await RecetteServer.Answering(async context =>
        {
            context.Response.StatusCode = status;
            if (body.Length > 0)
            {
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(body);
            }
        });
        using var foundry = Instance(recette.Address, operation: operation);

        var run = await CliProcess.In(Variables(foundry, recette), ["call", "acme-payments", .. typed.Split(' '), "--target", "recette", "--allow-write"]);

        Assert.Equal((code, expected, string.Empty), (run.ExitCode, run.Output, run.Errors));
        Assert.Single(recette.Requests);
        AssertTellsNothingOf(Secret, run);
    }

    // 307 and 308 ask to send the same write elsewhere: it is the answer, nobody else receives the write nor the secret.
    [Theory]
    [InlineData(303)]
    [InlineData(307)]
    [InlineData(308)]
    public async Task A_write_follows_no_redirect(int status)
    {
        await using var elsewhere = await RecetteServer.Answering(201, "{}");
        await using var recette = await RecetteServer.Answering(context =>
        {
            (context.Response.StatusCode, context.Response.Headers.Location) = (status, elsewhere.Address + "/payments/pay_7Hk2/refunds");
            return Task.CompletedTask;
        });
        using var foundry = Instance(recette.Address, operation: Creating);

        var run = await CliProcess.In(Variables(foundry, recette), Allowed);

        Assert.Equal((3, "response the contract does not declare · " + status + " (recette)\n"), (run.ExitCode, run.Output));
        Assert.Single(recette.Requests);
        Assert.Empty(elsewhere.Requests);
    }

    // A closed connection makes .NET send again, by itself, a request it has begun to send no content for: a write must not be one.
    [Theory]
    [InlineData(Deleting, "refunds.delete rf_1", "DELETE /v2/refunds/rf_1 HTTP/1.1", false)]
    [InlineData(Searching, "payments.search", "POST /v2/payments/search HTTP/1.1", false)]
    [InlineData(Creating, "refunds.create pay_7Hk2 --amount 2500", "POST /v2/payments/pay_7Hk2/refunds HTTP/1.1", false)]
    [InlineData(Deleting, "refunds.delete rf_1", "DELETE /v2/refunds/rf_1 HTTP/1.1", true)]
    [InlineData(Searching, "payments.search", "POST /v2/payments/search HTTP/1.1", true)]
    public async Task A_write_the_recette_closes_on_leaves_once_with_or_without_a_body_or_a_proxy(string operation, string typed, string line, bool proxied)
    {
        using var recette = new ClosingRecette();
        using var foundry = Instance(recette.Address, operation: operation);
        var variables = new Dictionary<string, string>(Variables(foundry, null)) { ["SSL_CERT_FILE"] = recette.CertificateFile };
        if (proxied)
        {
            variables["HTTPS_PROXY"] = recette.ProxyAddress;
        }

        var run = await CliProcess.In(variables, ["call", "acme-payments", .. typed.Split(' '), "--target", "recette", "--allow-write"]);

        Assert.StartsWith(line + "\r\n", Assert.Single(recette.Requests), StringComparison.Ordinal);
        Assert.Equal(proxied ? 1 : 0, recette.Tunnels);
        Assert.Equal((3, string.Empty, "the exchange with the recette was cut before the end of its answer: the write may have been done, check on the recette before you send it again\n"),
            (run.ExitCode, run.Output, run.Errors));
    }

    // What keeps it from leaving twice is no body: a server that takes none on a DELETE answers it.
    [Fact]
    public async Task A_write_without_a_field_has_no_body_for_the_recette()
    {
        await using var recette = await RecetteServer.Answering(context =>
        {
            context.Response.StatusCode = context.Features.Get<IHttpRequestBodyDetectionFeature>()!.CanHaveBody || context.Request.ContentType is not null ? 400 : 204;
            return Task.CompletedTask;
        });
        using var foundry = Instance(recette.Address, operation: Deleting);

        var run = await CliProcess.In(Variables(foundry, recette), "call", "acme-payments", "refunds.delete", "rf_1", "--target", "recette", "--allow-write");

        Assert.Equal((0, "204 (recette)\n"), (run.ExitCode, run.Output));
        var headers = Assert.Single(recette.Requests).Headers;
        Assert.Equal("0", headers["Content-Length"]);
        Assert.DoesNotContain("Content-Type", headers.Keys);
        Assert.DoesNotContain("Transfer-Encoding", headers.Keys);
    }

    // Nobody listens: nothing was sent, and nothing says that it may have been done.
    [Fact]
    public async Task A_write_to_an_address_nobody_answers_at_was_not_done()
    {
        using var foundry = Instance("https://localhost:" + ClientGenerateTests.FreePort() + "/v2", operation: Deleting);

        var run = await CliRun.In(Variables(foundry, null), "call", "acme-payments", "refunds.delete", "rf_1", "--target", "recette", "--allow-write");

        Assert.Equal((3, string.Empty, "the recette does not answer: its address may be wrong or out of reach from this machine\n"), (run.ExitCode, run.Output, run.Errors));
    }

    // --allow-write=$ALLOW with ALLOW not set: an empty value allows nothing, on any target, and nobody is asked anything.
    [Theory]
    [InlineData("--target=recette", "")]
    [InlineData("--target=mock", "")]
    [InlineData("--target=recette", "no")]
    public async Task A_value_of_the_option_that_is_not_true_or_false_is_a_usage_error(string target, string value)
    {
        await using var recette = await RecetteServer.Answering(200, "{}");
        using var foundry = Instance(recette.Address, operation: Creating);

        var run = await CliRun.In(Variables(foundry, recette), [.. Refund, target, "--allow-write=" + value]);

        Assert.Equal((1, string.Empty), (run.ExitCode, run.Output));
        Assert.StartsWith("Invalid value for option '--allow-write': '" + value + "' is not a boolean\nUsage: foundry call ", run.Errors, StringComparison.Ordinal);
        Assert.Empty(foundry.Requests);
        Assert.Empty(recette.Requests);
    }

    // Ctrl+C, or SIGTERM at the time limit of a pipeline, while the recette handles the write: the run still ends with 130, and says what may be done.
    [Theory]
    [InlineData("INT")]
    [InlineData("TERM")]
    public async Task A_write_interrupted_once_sent_is_told_as_perhaps_done(string signal)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "signals");
        const string expected = "the command was interrupted before the end of the answer of the recette: the write may have been done, check on the recette before you send it again";

        var line = await InterruptedAsync(Deleting, signal, "en_US.UTF-8", "refunds.delete", "rf_1", "--allow-write");
        var json = await InterruptedAsync(Deleting, signal, "en_US.UTF-8", "refunds.delete", "rf_1", "--allow-write", "--json");

        Assert.Equal((130, string.Empty, expected + "\n"), (line.ExitCode, line.Output, line.Errors));
        Assert.Equal((130, string.Empty), (json.ExitCode, json.Errors));
        var document = await PublishedAsync(json.Output);
        Assert.Equal(("unavailable", "RecetteWriteUnconfirmed.Stopped", expected), (document.GetProperty("outcome").GetString(),
            document.GetProperty("refusal").GetProperty("reason").GetString(), document.GetProperty("refusal").GetProperty("message").GetString()));
    }

    [Fact]
    public async Task In_french_too_an_interrupted_write_is_told_and_an_interrupted_reading_says_nothing()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "signals");

        var write = await InterruptedAsync(Deleting, "TERM", "fr_FR.UTF-8", "refunds.delete", "rf_1", "--allow-write");
        var reading = await InterruptedAsync(Reading, "TERM", "fr_FR.UTF-8", "refunds.get", "rf_1");

        Assert.Equal((130, "la commande a été interrompue avant la fin de la réponse de la recette : l'écriture a peut-être été faite, vérifiez sur la recette avant de la renvoyer\n"), (write.ExitCode, write.Errors));
        Assert.Equal((130, string.Empty, string.Empty), (reading.ExitCode, reading.Output, reading.Errors));
    }

    /// <summary>A call on a recette that holds its answer, which receives this signal once the recette has the request.</summary>
    private static async Task<CliProcess> InterruptedAsync(string operation, string signal, string locale, params string[] typed)
    {
        var reached = new TaskCompletionSource();
        var over = new TaskCompletionSource();
        await using var recette = await RecetteServer.Answering(context =>
        {
            reached.TrySetResult();
            return over.Task;
        });
        using var foundry = Instance(recette.Address, operation: operation);
        try
        {
            var run = await CliProcess.Stopped(new Dictionary<string, string>(Variables(foundry, recette)) { ["LANG"] = locale }, signal, reached.Task, ["call", "acme-payments", .. typed, "--target", "recette"]);
            Assert.Single(recette.Requests);
            return run;
        }
        finally
        {
            over.SetResult();
        }
    }

    // The recette received the write and gave no whole answer: it may be done, so it is not sent again and the message says to look first.
    [Theory]
    [InlineData(false, "RecetteWriteUnconfirmed.Interrupted", "the exchange with the recette was cut before the end of its answer: the write may have been done, check on the recette before you send it again\n")]
    [InlineData(true, "RecetteWriteUnconfirmed.TooLarge", "the answer of the recette is too long to be shown: the write may have been done, check on the recette before you send it again\n")]
    public async Task A_write_without_a_whole_answer_is_told_as_perhaps_done_and_is_not_sent_again(bool long_, string reason, string expected)
    {
        await using var recette = await RecetteServer.Answering(async context =>
        {
            if (long_)
            {
                context.Response.ContentLength = 2 * 1024 * 1024;
                await context.Response.WriteAsync(new string(' ', 2 * 1024 * 1024));
                return;
            }

            context.Abort();
        });
        using var foundry = Instance(recette.Address, operation: Creating);

        var line = await CliProcess.In(Variables(foundry, recette), Allowed);
        Assert.Single(recette.Requests);
        var json = await CliProcess.In(Variables(foundry, recette), [.. Allowed, "--json"]);

        Assert.Equal((3, string.Empty, expected), (line.ExitCode, line.Output, line.Errors));
        var document = await PublishedAsync(json.Output);
        Assert.Equal((3, "unavailable", reason, JsonValueKind.Null), (json.ExitCode, document.GetProperty("outcome").GetString(), document.GetProperty("refusal").GetProperty("reason").GetString(), document.GetProperty("status").ValueKind));
        Assert.Equal(2, recette.Requests.Count);
    }

    // Too slow, the write may be done as well: 30 seconds are not waited for here.
    [Theory]
    [InlineData("en", "the recette did not answer in time: the write may have been done, check on the recette before you send it again")]
    [InlineData("fr", "la recette n'a pas répondu à temps : l'écriture a peut-être été faite, vérifiez sur la recette avant de la renvoyer")]
    public void A_write_answered_too_late_is_told_as_perhaps_done(string language, string expected)
    {
        var told = new CallRefusals(MessageBundle.ForCommandLine(language == "fr" ? Language.French : Language.English), "RecetteCallFailed").Of(new RecetteWriteUnconfirmedException(RecetteFailure.TooSlow));

        Assert.Equal((3, "RecetteWriteUnconfirmed.TooSlow", expected), told);
    }

    // A reading cut the same way wrote nothing: nothing is to be checked.
    [Fact]
    public async Task A_reading_without_a_whole_answer_is_told_without_a_write()
    {
        await using var recette = await RecetteServer.Answering(context =>
        {
            context.Abort();
            return Task.CompletedTask;
        });
        using var foundry = Instance(recette.Address, operation: Reading);

        var run = await CliProcess.In(Variables(foundry, recette), "call", "acme-payments", "refunds.get", "rf_1", "--target", "recette");

        Assert.Equal((3, "the exchange with the recette was cut before the end of its answer\n"), (run.ExitCode, run.Errors));
    }

    // A field of the contract named as the option goes after --, and does not allow the write.
    [Fact]
    public async Task After_the_separator_allow_write_is_a_field_of_the_contract()
    {
        await using var recette = await RecetteServer.Answering(201, "{}");
        using var foundry = Instance(recette.Address, operation: Creating.Replace("amount", "allow-write", StringComparison.Ordinal));
        string[] call = ["call", "acme-payments", "refunds.create", "pay_7Hk2", "--target", "recette"];

        var refused = await CliProcess.In(Variables(foundry, recette), [.. call, "--", "--allow-write", "1"]);
        var sent = await CliProcess.In(Variables(foundry, recette), [.. call, "--allow-write", "--", "--allow-write", "1"]);

        Assert.Equal((1, Disabled), (refused.ExitCode, refused.Errors));
        Assert.Equal((0, """{"allow-write":1}"""), (sent.ExitCode, Assert.Single(recette.Requests).Body));
    }

    [Theory]
    [InlineData("en_US.UTF-8", "Allow a write outside the mock")]
    [InlineData("fr_FR.UTF-8", "Permet d'écrire hors du mock")]
    public async Task The_help_names_the_option(string locale, string words)
    {
        var run = await CliProcess.In(new Dictionary<string, string> { ["LANG"] = locale }, "call", "--help");

        var help = string.Join(' ', run.Output.Split((char[])[' ', '\n'], StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains("--allow-write " + words, help, StringComparison.Ordinal);
    }
}
