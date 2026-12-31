using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Foundry.IntegrationTest.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

// Walking skeleton of S1_Inès lit dans la proposition que « valeurs limites » n'a pas tourné
/// <summary>
/// <c>POST /api/proposals</c> for a team space that switched <c>boundary.values</c> off, through the production wiring: its
/// own team folder on disk, a fake clock and a Microcks in a container. The answered proposal names the technique it did not run.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class DisabledTechniqueWalkingSkeletonTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Contract = """
        openapi: 3.0.3
        info:
          title: Disabled Technique API
          version: "1.0"
        paths:
          /orders:
            post:
              requestBody:
                required: true
                content:
                  application/json:
                    schema:
                      type: object
                      required: [price]
                      properties:
                        price:
                          type: number
                          minimum: 1.00
                          maximum: 100.00
              responses:
                "200":
                  description: Accepted
                  content:
                    application/json:
                      schema:
                        type: object
                "400":
                  description: Refused
                  content:
                    application/json:
                      schema:
                        type: object
        """;

    [Fact]
    public async Task The_generated_proposal_names_the_technique_the_team_switched_off()
    {
        var teamSpaces = Directory.CreateTempSubdirectory("foundry-disabled-technique-");
        try
        {
            var settings = Directory.CreateDirectory(Path.Combine(teamSpaces.FullName, "payments-team", ".foundry"));
            await File.WriteAllTextAsync(
                Path.Combine(settings.FullName, "config.yaml"),
                "seed: 4211\nprLanguage: fr\ndisabledAlgorithms:\n  - boundary.values\n",
                TestContext.Current.CancellationToken);
            using var host = new TeamFolderHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), teamSpaces.FullName);
            using var client = host.CreateClient();
            using var file = new ByteArrayContent(Encoding.UTF8.GetBytes(Contract));
            file.Headers.ContentType = new MediaTypeHeaderValue("application/yaml");
            using var form = new MultipartFormDataContent
            {
                { file, "contract", "disabled-technique-api.yaml" },
                { new StringContent("boundary-values"), "technique" },
                { new StringContent("nominal"), "technique" },
            };
            using var request = ContractApiTest.Request(HttpMethod.Post, "/api/proposals", "payments-team");
            request.Content = form;

            using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
            var proposal = await ContractApiTest.Body(response);
            Assert.Equal(JsonValueKind.Array, proposal.GetProperty("items").ValueKind);
            Assert.Equal(
                [("DisabledTechnique", "boundary-values")],
                proposal.GetProperty("notes").EnumerateArray()
                    .Select(note => (note.GetProperty("reason").GetString(), string.Join(",", note.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString())))));
        }
        finally
        {
            teamSpaces.Delete(recursive: true);
        }
    }

    private sealed class TeamFolderHost(string microcks, string teamSpaces) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks,
            ["foundry.team-spaces.directory"] = teamSpaces,
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FakeTimeProvider())));
        }
    }
}
