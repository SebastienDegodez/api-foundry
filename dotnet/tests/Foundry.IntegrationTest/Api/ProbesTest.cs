using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Foundry.IntegrationTest.Api;

public sealed class ProbesTest(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("/q/health")]
    [InlineData("/q/health/live")]
    [InlineData("/q/health/ready")]
    [InlineData("/q/health/started")]
    public async Task Answers_up_on_every_probe_path(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"status":"UP","checks":[]}""", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
