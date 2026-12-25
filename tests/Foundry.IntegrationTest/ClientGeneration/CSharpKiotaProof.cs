using System.Text.RegularExpressions;
using Foundry.Domain.ClientGeneration;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>The proof in .NET: the client published in Native AOT without a warning, then called by the program published.</summary>
public sealed partial class CSharpKiotaProof() : KiotaProof(ClientLanguage.CSharp)
{
    private const string Program = "order-proof";

    private protected override async Task<ProcessRun> CallAsync(DirectoryInfo checkout, ClientName name, CancellationToken token)
    {
        var published = await AotClientProject.PublishAsync(checkout.FullName, Program, ProgramOf(name), token);
        return published.ExitCode != 0 || Warning().IsMatch(published.Output)
            ? new ProcessRun(1, published.Output)
            : await ProcessRun.Of(AotClientProject.Executable(checkout.FullName, Program), [ExamplesFile], checkout.FullName, TimeSpan.FromMinutes(2), token);
    }

    [GeneratedRegex(@"warning (IL[23]\d{3}|AOT)|: warning ", RegexOptions.CultureInvariant)]
    private static partial Regex Warning();

    /// <summary>
    /// The program of the proof: for each example of the file given, its request read into the model Kiota generated, sent by
    /// the generated client; one line per example: its name, the status received, the answer written back by Kiota, and the
    /// type that carried it (the model, the exception generated for the status, or Kiota's ApiException for an undeclared one).
    /// </summary>
    private static string ProgramOf(ClientName name) => $$"""
        using System.Text.Json.Nodes;
        using Microsoft.Kiota.Abstractions;
        using Microsoft.Kiota.Abstractions.Authentication;
        using Microsoft.Kiota.Abstractions.Serialization;
        using Microsoft.Kiota.Bundle;
        using Microsoft.Kiota.Http.HttpClientLibrary;
        using {{name.Value}};
        using {{name.Value}}.Models;

        var status = new StatusRecorder();
        var handlers = KiotaClientFactory.CreateDefaultHandlers();
        handlers.Add(status);
        var client = new {{name.ClassName}}(new DefaultRequestAdapter(new AnonymousAuthenticationProvider(), httpClient: KiotaClientFactory.Create(handlers)));
        foreach (var example in JsonNode.Parse(File.ReadAllText(args[0]))!.AsArray())
        {
            var request = await KiotaJsonSerializer.DeserializeAsync(example!["request"]!.ToJsonString(), OrderRequest.CreateFromDiscriminatorValue);
            string answer;
            try
            {
                var order = await client.Orders.PostAsync(request!);
                answer = $"{status.Status}\t{await KiotaJsonSerializer.SerializeAsStringAsync(order!)}\tOrder";
            }
            catch (Problem problem)
            {
                answer = $"{problem.ResponseStatusCode}\t{await KiotaJsonSerializer.SerializeAsStringAsync(problem)}\tProblem";
            }
            catch (ApiException undeclared)
            {
                answer = $"{undeclared.ResponseStatusCode}\tnull\tApiException";
            }
            Console.WriteLine($"{(string)example["name"]!}\t{answer}");
        }

        internal sealed class StatusRecorder : DelegatingHandler
        {
            public int Status { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var response = await base.SendAsync(request, cancellationToken);
                Status = (int)response.StatusCode;
                return response;
            }
        }
        """;
}
