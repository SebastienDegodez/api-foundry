using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.IntegrationTest.Cli;

/// <summary>The answers of a recette the command line gives up on (FR-502): too slow, before its headers or in its body, or too long. The failure keeps no cause.</summary>
public sealed class HttpRecettesTests
{
    [Fact]
    public async Task A_recette_that_accepts_the_connection_and_says_nothing_is_too_slow()
    {
        using var silent = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        silent.Start();
        var call = RecetteCall.Of(RecetteAddress.Of("https://" + silent.LocalEndpoint), "/refunds", string.Empty)!;

        var failed = await Assert.ThrowsAsync<RecetteUnreachableException>(() => new HttpRecettes(TimeSpan.FromMilliseconds(300))
            .SendAsync(call, new MockRequest("GET", new Dictionary<string, string>(), string.Empty), TestContext.Current.CancellationToken));

        Assert.Equal((RecetteFailure.TooSlow, null), (failed.Failure, failed.InnerException));
    }

    [Theory]
    [InlineData(HttpRecettes.BodyBound, true, 0)]
    [InlineData(HttpRecettes.BodyBound + 1, true, 3)]
    [InlineData(HttpRecettes.BodyBound + 1, false, 3)]
    public async Task An_answer_over_the_bound_is_refused_whole_whether_it_says_its_length_or_not(int length, bool said, int code)
    {
        await using var recette = await RecetteServer.Answering(async context =>
        {
            context.Response.ContentLength = said ? length : null;
            await context.Response.Body.WriteAsync(new byte[length].Select(_ => (byte)' ').ToArray());
        });
        using var foundry = new LocalAnswers(target => (200, target.EndsWith("/recette", StringComparison.Ordinal)
            ? "{\"address\":\"" + recette.Address + "\"}"
            : target.StartsWith("/api/portal/catalogue", StringComparison.Ordinal) ? """{"apis":[]}""" : """{"owner":{"kind":"team","teams":["payments-team"]},"operation":{"operation":"refunds.list","key":"GET /refunds","responses":["200"],"security":["http bearer"],"fields":[]}}"""));

        var run = await CliProcess.In(
            new Dictionary<string, string> { ["LANG"] = "en_US.UTF-8", ["FOUNDRY_URL"] = foundry.Address, ["SSL_CERT_FILE"] = recette.CertificateFile, ["FOUNDRY_RECETTE_SECRET_ACME_PAYMENTS"] = "rct_9Xp2Lm7Q" },
            "call", "acme-payments", "refunds.list", "--target", "recette");

        Assert.Equal((code, code == 0 ? string.Empty : "the answer of the recette is too long to be shown\n"), (run.ExitCode, run.Errors));
    }
}
