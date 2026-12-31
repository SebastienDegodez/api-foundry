using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>The host of a test does not answer what the contract does not say (#1203).</summary>
public sealed class ContractWitnessTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    [Fact]
    public async Task An_answer_the_contract_does_not_say_is_thrown_at_the_test()
    {
        var thrown = await Assert.ThrowsAsync<ContractDifferenceException>(() => AskAsync("/api/my-team-spaces"));

        Assert.Contains("GET /api/my-team-spaces: 418 is not declared: a teapot", thrown.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_answer_at_an_address_out_of_the_contract_reaches_the_caller() => Assert.Equal("a teapot", await AskAsync("/bff/teapot"));

    /// <summary>The answer a caller reads of a host that is a teapot at every address.</summary>
    private async Task<string> AskAsync(string address)
    {
        var app = new ApplicationBuilder(host.Services);
        host.Services.GetServices<IStartupFilter>().OfType<ContractWitness>().Single().Configure(next => next.Run(async context =>
        {
            context.Response.StatusCode = StatusCodes.Status418ImATeapot;
            await context.Response.WriteAsync("a teapot", context.RequestAborted);
        }))(app);
        using var answer = new MemoryStream();
        var call = new DefaultHttpContext { RequestServices = host.Services };
        (call.Request.Method, call.Request.Path, call.Response.Body) = ("GET", address, answer);

        await app.Build()(call);

        return System.Text.Encoding.UTF8.GetString(answer.ToArray());
    }
}
