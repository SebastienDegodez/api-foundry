using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>
/// Writes examples as an APIExamples <c>v1alpha1</c> file of Microcks: block style, operations keyed <c>VERB /path</c>
/// (<c>film</c> for a query of GraphQL),
/// <c>response.status</c> as a string, the headers a request sends (<c>Accept</c>) as text, request parameters and bodies
/// and response bodies as the YAML of their JSON, the example of a message as its <c>eventMessage</c> (headers and payload), a
/// number with the digits it was written with, the examples in the order they are given. A YAML node tree is built and
/// emitted: no reflection serializer, so the writer is Native AOT safe.
/// </summary>
internal sealed class YamlApiExamplesWriter : IApiExamplesWriterGateway
{
    private const string Version = "mocks.microcks.io/v1alpha1";
    private const string Kind = "APIExamples";

    private static readonly EmitterSettings Settings = EmitterSettings.Default
        .WithBestWidth(int.MaxValue)
        .WithIndentedSequences();

    private static YamlMappingNode Exchange(Example example) =>
        example.Response().Answers()
            ? new() { { Key("request"), Request(example.Request()) }, { Key("response"), Response(example.Response()) } }
            : new() { { Key("eventMessage"), Message(example.Request()) } };

    /// <summary>A message: its headers, and its content; one that is neither an object nor a list as the text of its JSON, the only form the schema of the file admits.</summary>
    private static YamlMappingNode Message(ExampleRequest request)
    {
        var node = new YamlMappingNode();
        if (request.Parameters.SendsHeaders())
        {
            node.Add(Key("headers"), Headers(request.Parameters));
        }

        if (request.Body is { } payload)
        {
            node.Add(Key("payload"), MessagePayload.Written(payload.Json));
        }

        return node;
    }

    private static YamlMappingNode Headers(ExampleParameters sent)
    {
        var headers = new YamlMappingNode();
        sent.ForEachHeader((name, value) => headers.Children[Key(name)] = Text(value));
        return headers;
    }

    private static YamlMappingNode Request(ExampleRequest request)
    {
        var node = new YamlMappingNode();
        if (!request.Parameters.IsEmpty())
        {
            var parameters = new YamlMappingNode();
            request.Parameters.ForEach((name, value) => parameters.Children[Key(name)] = Value(value));
            node.Add(Key("parameters"), parameters);
        }

        if (request.Parameters.SendsHeaders())
        {
            node.Add(Key("headers"), Headers(request.Parameters));
        }

        if (request.Body is { } body)
        {
            node.Add(Key("body"), Value(body));
        }

        return node.Children.Count == 0 ? new YamlMappingNode { Style = MappingStyle.Flow } : node;
    }

    private static YamlMappingNode Response(ExampleResponse response)
    {
        var node = new YamlMappingNode { { Key("status"), Text(response.Status) } };
        if (response.Payload is { } payload)
        {
            node.Add(Key("mediaType"), Text(payload.MediaType.Value));
            if (payload.Body is { } body)
            {
                node.Add(Key("body"), Value(body));
            }
        }

        return node;
    }

    /// <summary>The value as the YAML of its JSON; a body observed in traffic that its media type calls JSON but is not, as the text it was (E2.3).</summary>
    private static YamlNode Value(ExampleValue value) => ValueOf(value.Json);

    /// <summary>The APIExamples text of these examples, serialised in memory.</summary>
    public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken)
    {
        var operations = new YamlMappingNode();
        foreach (var example in examples.Stream())
        {
            Operation(operations, example.Operation().InExamplesFile()).Add(Key(example.Name()), Exchange(example));
        }

        return ValueTask.FromResult(FileText(api, operations));
    }

    /// <summary>The APIExamples text of this version with these operations, their examples already as YAML nodes.</summary>
    internal static string FileText(ApiIdentity api, YamlMappingNode operations)
    {
        var file = new YamlMappingNode
        {
            { Key("apiVersion"), Text(Version) },
            { Key("kind"), Text(Kind) },
            { Key("metadata"), new YamlMappingNode { { Key("name"), Text(api.Name.Value) }, { Key("version"), Text(api.Version.Value) } } },
            { Key("operations"), operations },
        };
        using var writer = new StringWriter();
        new YamlStream(new YamlDocument(file)).Save(new Emitter(writer, Settings), false);
        return writer.ToString();
    }

    /// <summary>The operation of this key among <paramref name="operations"/>, added when it is not there yet.</summary>
    internal static YamlMappingNode Operation(YamlMappingNode operations, string key)
    {
        var name = Key(key);
        if (operations.Children.TryGetValue(name, out var existing))
        {
            return (YamlMappingNode)existing;
        }

        var created = new YamlMappingNode();
        operations.Add(name, created);
        return created;
    }

    /// <summary>A JSON text as its YAML; a text that is not JSON as the text it is.</summary>
    internal static YamlNode ValueOf(string json) => JsonAsYaml.Parsed(json) ?? Text(json);

    internal static YamlScalarNode Key(string text) => Text(text);

    internal static YamlScalarNode Text(string text) => JsonAsYaml.Text(text);
}
