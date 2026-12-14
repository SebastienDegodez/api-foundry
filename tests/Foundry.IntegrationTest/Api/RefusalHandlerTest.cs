using System.Text.Json;
using Foundry.Api.Shared;
using Foundry.Api.Traffic;
using Foundry.Domain.Proposal;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What the host answers for a refusal no route of the tests reaches, with the JSON options of the host: an RFC 9457
/// problem (<c>application/problem+json</c>) with its status, title, detail, reason and parameters.
/// </summary>
public sealed class RefusalHandlerTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    [Fact]
    public async Task A_value_out_of_contract_under_the_corrected_value_names_where_in_the_detail_and_the_parameters()
    {
        var refused = new CorrectedValueOutOfContractException("request.body",
            new ConformanceFindings([new ConformanceFinding(ConformanceReason.OutOfEnum, "S, M, L", "items[0].size")]));

        var (context, problem) = await Answer(refused);

        Assert.Equal((422, "application/problem+json"), (context.Response.StatusCode, context.Response.ContentType));
        Assert.Equal((422, "CorrectedValueOutOfContract"), (problem.GetProperty("status").GetInt32(), problem.GetProperty("reason").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        var parameters = problem.GetProperty("parameters").Strings();
        Assert.Equal(2, parameters.Length);
        Assert.Equal("request.body", parameters[0]);
        Assert.Contains("items[0].size", parameters[1], StringComparison.Ordinal);
        Assert.Contains("S, M, L", parameters[1], StringComparison.Ordinal);
        Assert.Contains(parameters[1], problem.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_refusal_the_client_retries_says_when()
    {
        var (context, problem) = await Answer(new HarImportsBusyException());

        Assert.Equal((429, "1"), (context.Response.StatusCode, context.Response.Headers.RetryAfter.ToString()));
        Assert.Equal(("HarImportsBusy", 429), (problem.GetProperty("reason").GetString(), problem.GetProperty("status").GetInt32()));
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("detail").GetString()));
    }

    [Fact]
    public async Task An_exception_that_is_no_refusal_is_left_to_the_host()
    {
        var context = Context();

        Assert.False(await Handler().TryHandleAsync(context, new InvalidOperationException("bug"), TestContext.Current.CancellationToken));
        Assert.Equal(0, context.Response.Body.Length);
    }

    private async Task<(HttpContext Context, JsonElement Problem)> Answer(Exception exception)
    {
        var context = Context();
        Assert.True(await Handler().TryHandleAsync(context, exception, TestContext.Current.CancellationToken));
        context.Response.Body.Position = 0;
        using var problem = await JsonDocument.ParseAsync(context.Response.Body, cancellationToken: TestContext.Current.CancellationToken);
        return (context, problem.RootElement.Clone());
    }

    private RefusalHandler Handler() => new(host.Services.GetRequiredService<IOptions<JsonOptions>>());

    private static DefaultHttpContext Context()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.AcceptLanguage = "en";
        context.Response.Body = new MemoryStream();
        return context;
    }
}
