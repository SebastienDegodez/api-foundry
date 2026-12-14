using System.Net;
using System.Text;
using System.Text.Json;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The generation of the HTTP host calls the AI engine the team space chose (E4.4, E4.5): a gap of the contract that only
/// the AI fills (a price without example, maximum nor dictionary) is asked of the engine enabled for the team space, the
/// value it answers carries the origin of the AI, and the call is kept in the usage journal an administrator reads.
/// </summary>
public sealed class AiGenerationApiTest(AiGenerationApiTest.AiGenerationHost host) : IClassFixture<AiGenerationApiTest.AiGenerationHost>
{
    private const string Contract = """
        openapi: 3.0.3
        info:
          title: API Pastry
          version: "2.0"
        paths:
          /pastry:
            post:
              operationId: createPastry
              requestBody:
                required: true
                content:
                  application/json:
                    schema:
                      $ref: "#/components/schemas/Pastry"
              responses:
                "201":
                  description: Created
        components:
          schemas:
            Pastry:
              type: object
              required: [name, price]
              properties:
                name:
                  type: string
                  example: Millefeuille
                price:
                  type: number
                  minimum: 0.50
                  multipleOf: 0.50
        """;

    [Fact]
    public async Task A_generation_asks_the_engine_the_team_space_chose_and_keeps_its_call()
    {
        using var client = host.CreateClient();
        var request = Proposals.Request(HttpMethod.Post, "/api/proposals", "openai-team");
        request.Content = new MultipartFormDataContent
        {
            { new ByteArrayContent(Encoding.UTF8.GetBytes(Contract)), "contract", "pastry-ai-gap.yaml" },
            { new StringContent("nominal"), "technique" },
        };

        var (status, proposal) = await Proposals.SendAsync(client, request);

        Assert.Equal(HttpStatusCode.Created, status);
        Assert.Contains("price", host.Engine.AskedFields, StringComparer.Ordinal);
        var origins = proposal.GetProperty("items").EnumerateArray()
            .SelectMany(item => item.GetProperty("values").EnumerateArray())
            .Where(value => value.GetProperty("path").GetString()!.EndsWith("price", StringComparison.Ordinal))
            .Select(value => value.GetProperty("origin").GetString());
        Assert.Contains(origins, origin => origin is not null && origin.StartsWith("ai openai", StringComparison.Ordinal));
        var journal = host.Services.GetRequiredService<IAiUsageJournalGateway>();
        Assert.Equal([new TeamSpaceId("openai-team")], await journal.TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    // E4.5: an AI value once written is not asked again, unless the person asks the AI to regenerate it
    [Fact]
    public async Task A_generation_asks_the_engine_again_for_the_values_it_wrote_only_when_the_form_asks_to_regenerate_them()
    {
        using var fresh = new AiGenerationHost();
        using var client = fresh.CreateClient();

        await Generate(client);
        await Generate(client);
        var askedOnce = fresh.Engine.AskedFields.Count(field => field == "price");
        await Generate(client, new StringContent("true"));

        Assert.Equal(1, askedOnce);
        Assert.Equal(2, fresh.Engine.AskedFields.Count(field => field == "price"));
    }

    private static async Task Generate(HttpClient client, HttpContent? regenerateAi = null)
    {
        var request = Proposals.Request(HttpMethod.Post, "/api/proposals", "openai-team");
        var form = new MultipartFormDataContent
        {
            { new ByteArrayContent(Encoding.UTF8.GetBytes(Contract)), "contract", "pastry-ai-gap.yaml" },
            { new StringContent("nominal"), "technique" },
        };
        if (regenerateAi is not null)
        {
            form.Add(regenerateAi, "regenerateAi");
        }

        request.Content = form;
        Assert.Equal(HttpStatusCode.Created, (await Proposals.SendAsync(client, request)).Status);
    }

    /// <summary>A host enabling an engine for openai-team only, answering a price, recording what it is asked.</summary>
    public sealed class AiGenerationHost : FoundryHost
    {
        public RecordingEngine Engine { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureServices(services => services.AddSingleton<IAiEngineGateway>(Engine));
        }
    }

    /// <summary>The engine of the host, at the port: enabled for openai-team, it proposes 2.50 for every field it is asked.</summary>
    public sealed class RecordingEngine : IAiEngineGateway
    {
        private readonly List<string> asked = [];

        public IReadOnlyList<string> AskedFields => [.. asked];

        public IReadOnlyList<EnabledEngine> Enabled() =>
            [new(new AiProvider("openai"), "test-model", EnabledSpaces.Only([new TeamSpaceId("openai-team")]), new EngineConnection("openai", string.Empty))];

        private AiAnswer? Fill(AiQuestion question)
        {
            asked.AddRange(question.Fields.Select(field => field.Name));
            return new AiAnswer("test-model", [.. question.Fields.Select(_ => new AiReply("2.5", null))]);
        }

        public ValueTask<AiAnswer?> FillAsync(AiQuestion question, CancellationToken cancellationToken) => ValueTask.FromResult(Fill(question));
    }
}
