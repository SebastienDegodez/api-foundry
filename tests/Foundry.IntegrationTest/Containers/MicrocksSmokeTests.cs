using System.Net;
using System.Text;
using System.Text.Json;

namespace Foundry.IntegrationTest.Containers;

[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class MicrocksSmokeTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private static readonly HttpClient Http = new();

    [Fact]
    public async Task Microcks_imports_the_Order_API_reference_contract()
    {
        var token = TestContext.Current.CancellationToken;

        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/order-api-1.3.yaml"));

        using var services = JsonDocument.Parse(await Http.GetStringAsync(new Uri(infrastructure.Microcks.GetHttpEndpoint(), "api/services?page=0&size=100"), token));
        Assert.Contains(services.RootElement.EnumerateArray(), service =>
            service.GetProperty("name").GetString() == "Order API" && service.GetProperty("version").GetString() == "1.3");
    }

    [Fact]
    public async Task Microcks_serves_the_LLM_simulation_the_tests_import_as_a_mock()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("openai/openai-ai-engine.yaml"));
        // Microcks names the API in the path with « + » between words (GetRestMockEndpoint keeps the spaces).
        var mock = new Uri(infrastructure.Microcks.GetHttpEndpoint(), "rest/OpenAI-compatible+AI+engine/1.0.0/chat/completions");
        using var request = new StringContent(
            """{"model":"gpt-4o-mini","messages":[{"role":"user","content":"1. POST /pastry request.body.price (price)"}]}""",
            new System.Net.Http.Headers.MediaTypeHeaderValue("application/json"));

        using var response = await Http.PostAsync(mock, request, token);

        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync(token));
        using var completion = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        Assert.Equal("gpt-4o-mini", completion.RootElement.GetProperty("model").GetString());
    }
}
