using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>
/// Writes examples as an APIExamples <c>v1alpha1</c> file of Microcks: block style, operations keyed <c>VERB /path</c>,
/// <c>response.status</c> as a string, the headers a request sends (<c>Accept</c>) as text, request parameters and bodies
/// and response bodies as the YAML of their JSON, a
/// number with the digits it was written with, the examples in the order they are given. A YAML node tree is built and
/// emitted: no reflection serializer, so the writer is Native AOT safe.
/// </summary>
public sealed class YamlApiExamplesWriter : IApiExamplesWriterGateway
{
    private const string Version = "mocks.microcks.io/v1alpha1";
    private const string Kind = "APIExamples";

    private static readonly EmitterSettings Settings = EmitterSettings.Default
        .WithBestWidth(int.MaxValue)
        .WithIndentedSequences();

    public string Write(ApiIdentity api, ExampleSet examples)
    {
        var operations = new YamlMappingNode();
        foreach (var example in examples.Stream())
        {
            Operation(operations, example.Operation().Value).Add(Key(example.Name()), Exchange(example));
        }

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

    private static YamlMappingNode Operation(YamlMappingNode operations, string key)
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

    private static YamlMappingNode Exchange(Example example) =>
        new() { { Key("request"), Request(example.Request()) }, { Key("response"), Response(example.Response()) } };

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
            var headers = new YamlMappingNode();
            request.Parameters.ForEachHeader((name, value) => headers.Children[Key(name)] = Text(value));
            node.Add(Key("headers"), headers);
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
    private static YamlNode Value(ExampleValue value) => JsonAsYaml.Parsed(value.Json) ?? Text(value.Json);

    private static YamlScalarNode Key(string text) => Text(text);

    private static YamlScalarNode Text(string text) => JsonAsYaml.Text(text);

    /// <summary>The async twin of <see cref="Write"/>: the same APIExamples text, serialised in memory.</summary>
    public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(Write(api, examples));
}
