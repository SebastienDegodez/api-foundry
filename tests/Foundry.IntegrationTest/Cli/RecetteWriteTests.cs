using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Cli;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;
using Microsoft.AspNetCore.Http;
using static Foundry.IntegrationTest.Cli.RecetteCallTests;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>--allow-write</c> of <c>foundry call</c> (FR-506), run in a process of its own: without it, no operation the contract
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

        var line = await CliProcess.In(Variables(foundry, recette), call);
        var french = await CliProcess.In(new Dictionary<string, string>(Variables(foundry, recette)) { ["LANG"] = "fr_FR.UTF-8" }, call);
        var json = await CliProcess.In(Variables(foundry, recette), [.. call, "--json"]);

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

        var refused = await CliProcess.In(variables, RefundOnRecette);
        var allowed = await CliProcess.In(variables, Allowed);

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
    [InlineData(Creating, "refunds.create pay_7Hk2 --amount 2500", 201, "", 0, "201 (recette)\n")]
    [InlineData(Deleting, "refunds.delete rf_1", 204, "", 0, "204 (recette)\n")]
    [InlineData(Creating, "refunds.create pay_7Hk2 --amount 2500", 422, """{"code":"AMOUNT_EXCEEDS_PAYMENT","message":"too much"}""", 2, "422 AMOUNT_EXCEEDS_PAYMENT · too much (recette)\n")]
    [InlineData(Creating, "refunds.create pay_7Hk2 --amount 2500", 503, "", 3, "response the contract does not declare · 503 (recette)\n")]
    [InlineData(Creating, "refunds.create pay_7Hk2 --amount 2500", 201, """{"refundId":"rf_1","by":"rct_9Xp2Lm7Q"}""", 0, "each *** hides a value or a name that repeats 4 characters in a row of the secret, perhaps by chance · 201 · refundId rf_1 · by *** (recette)\n")]
    public async Task What_the_recette_answers_to_a_write_is_told_as_for_a_reading_and_the_write_is_never_sent_again(string operation, string typed, int status, string body, int code, string expected)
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
