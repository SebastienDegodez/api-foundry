using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>
/// Writes examples as an APIExamples <c>v1alpha1</c> file of Microcks: block style, operations keyed <c>VERB /path</c>,
/// <c>response.status</c> as a string, numbers with their exact decimals (<c>0.00</c>), keys in a fixed order, so the same
/// examples give the same bytes. The bytes are those of the Java writer (Jackson's YAML generator over SnakeYAML): see
/// <see cref="YamlEmitter"/> and <see cref="JacksonQuoting"/>. Port of <c>YamlApiExamplesWriter.java</c>.
/// </summary>
public sealed class YamlApiExamplesWriter : IApiExamplesWriterGateway
{
    public string Write(ApiIdentity api, ExampleSet examples)
    {
        var file = new EmittedMapping();
        file.Set("apiVersion", Text("mocks.microcks.io/v1alpha1"));
        file.Set("kind", Text("APIExamples"));
        var metadata = file.Object("metadata");
        metadata.Set("name", Text(api.Name.Value));
        metadata.Set("version", Text(api.Version.Value));
        var operations = file.Object("operations");
        foreach (var example in examples.Stream())
        {
            Operation(operations, example).Set(example.Name(), ExampleNode(example));
        }

        return YamlEmitter.Emit(file);
    }

    private static EmittedMapping Operation(EmittedMapping operations, Example example)
    {
        var key = example.Operation().Value;
        return operations.Get(key) as EmittedMapping ?? operations.Object(key);
    }

    private static EmittedMapping ExampleNode(Example example) =>
        new EmittedMapping().Set("request", Request(example.Request())).Set("response", Response(example.Response()));

    private static EmittedMapping Request(ExampleRequest request)
    {
        var node = new EmittedMapping();
        if (!request.Parameters.IsEmpty())
        {
            var parameters = node.Object("parameters");
            request.Parameters.ForEach((name, value) => parameters.Set(name, Tree(value)));
        }

        if (request.Body is { } body)
        {
            node.Set("body", Tree(body));
        }

        return node;
    }

    private static EmittedMapping Response(ExampleResponse response)
    {
        var node = new EmittedMapping().Set("status", Text(response.Status));
        if (response.Payload is { } payload)
        {
            node.Set("mediaType", Text(payload.MediaType.Value));
            if (payload.Body is { } body)
            {
                node.Set("body", Tree(body));
            }
        }

        return node;
    }

    /// <summary>The value as JSON; a body observed in traffic that its media type calls JSON but is not, as the text it was (E2.3).</summary>
    private static EmittedNode Tree(ExampleValue value)
    {
        try
        {
            return Node(JsonTree.ReadExact(value.Json));
        }
        catch (FormatException)
        {
            return Text(value.Json);
        }
    }

    private static EmittedNode Node(JsonTree tree)
    {
        if (tree.IsObject)
        {
            var mapping = new EmittedMapping();
            foreach (var (name, member) in tree.Properties())
            {
                mapping.Set(name, Node(member));
            }

            return mapping;
        }

        return tree switch
        {
            { IsArray: true } => new EmittedSequence([.. tree.Elements().Select(Node)]),
            { IsTextual: true } => Text(tree.AsText()),
            { IsInteger: true } => EmittedScalar.Plain(tree.IntegerValue.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            { IsDecimal: true } => EmittedScalar.Plain(tree.DecimalValue.ToString()),
            { IsBoolean: true } => EmittedScalar.Plain(tree.AsText()),
            _ => EmittedScalar.Plain("null"),
        };
    }

    private static EmittedScalar Text(string text) => new(text, JacksonQuoting.StyleOfText(text));
}
