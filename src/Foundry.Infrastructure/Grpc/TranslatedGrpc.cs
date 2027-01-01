using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.Infrastructure.Grpc;

/// <summary>
/// The methods of a gRPC service, each told as an operation of an OpenAPI 3.1 document: the reader, the checks and the editor of the REST
/// examples then work on it as they are, no second engine. The message a method takes is the body of a request, the one it gives the body of
/// the response, both in the JSON the mock reads. A method that exchanges a stream, whose messages lead to a type no file read declares, or that takes or gives a value without field, is in
/// neither document, and says why.
/// </summary>
internal sealed class TranslatedGrpc
{
    private readonly GrpcContractText contract;
    private readonly GrpcFileTypes types;

    /// <summary>The types each message names: they are asked for again by every method that leads to it.</summary>
    private readonly Dictionary<string, IReadOnlyList<string?>> named = new(StringComparer.Ordinal);

    private TranslatedGrpc(GrpcContractText contract, ProtoService service, GrpcFileTypes types)
    {
        this.contract = contract;
        this.types = types;
        Methods = [.. service.Methods.Select(Method)];
    }

    internal string Service => contract.Service;

    internal string Version => contract.Version;

    /// <summary>The methods, in the order of the service.</summary>
    internal IReadOnlyList<TranslatedMethod> Methods { get; }

    /// <summary>
    /// The service this text describes: that of a contract of Microcks, which names it, else the only one a <c>.proto</c> file declares in a package,
    /// as Microcks names a service and its version from them; none when it is no such text.
    /// </summary>
    internal static TranslatedGrpc? Of(string content)
    {
        try
        {
            var held = GrpcContractText.Of(content);
            IReadOnlyList<ProtoFile> files = [.. (held?.Files ?? [content]).Select(ProtoFileReader.Of)];
            if (files.SelectMany(file => file.Messages).Any(GivesANameTwice))
            {
                return null;
            }

            var services = files.Where(file => file.Package.Length > 0).SelectMany(file => file.Services.Select(service => (Name: file.Package + "." + service.Name, Service: service)))
                .Where(service => held is null || service.Name == held.Service).ToList();
            return services is [(var name, { Methods.Count: > 0 } only)]
                ? new TranslatedGrpc(held ?? new GrpcContractText(name, [content]), only, GrpcFileTypes.Of(files))
                : null;
        }
        catch (ContractNotReadableException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether Microcks imports the service this text describes: it holds it already, or it finds the line it looks for in the file, whose spaces,
    /// quotes and semicolon it compares as they are.
    /// </summary>
    internal static bool IsImported(string content) =>
        GrpcContractText.Of(content) is not null || content.Split('\n').Select(line => line.Trim())
            .Any(line => line.StartsWith("syntax = \"proto3\";", StringComparison.Ordinal) || line.StartsWith("syntax=\"proto3\";", StringComparison.Ordinal));

    /// <summary>What protobuf sends of the message that method takes.</summary>
    internal ExampleValue OnTheWire(TranslatedMethod method, ExampleValue written) => new GrpcOnTheWire(types).Of(method.Sent, written);

    /// <summary>Whether two fields of a message, or of one it holds, have the same name in JSON, which protobuf refuses.</summary>
    private static bool GivesANameTwice(ProtoMessage message) =>
        message.Fields.DistinctBy(field => field.JsonName).Count() < message.Fields.Count || message.Messages.Any(GivesANameTwice);

    /// <summary>The operation of the documents that stands for that method.</summary>
    internal static string RequestOf(string method) => "POST " + PathOf(method);

    /// <summary>The document the examples are designed from; none when no method has an example.</summary>
    internal string? Design() => Methods.Any(method => method.Unserved is null) ? Written(new GrpcSchemas(types, designed: true)) : null;

    /// <summary>The document the examples are held against.</summary>
    internal string Checks() => Written(new GrpcSchemas(types, designed: false));

    /// <summary>The fields of an exchange of that method the contract refuses beside its schemas: a second member of an exclusive choice.</summary>
    internal IEnumerable<string> GivenAgain(string method, JsonObject exchange)
    {
        var choices = new GrpcChoices(types);
        return Methods.Where(served => served.Name == method).SelectMany(served => choices.GivenAgain(served.Sent, (exchange["request"] as JsonObject)?["body"]).Select(field => "request." + field)
            .Concat(choices.GivenAgain(served.Received, (exchange["response"] as JsonObject)?["body"])));
    }

    private static string PathOf(string method) => "/" + method;

    private string Written(GrpcSchemas schemas)
    {
        var served = Methods.Where(method => method.Unserved is null).ToList();
        return ToldOperations.Written(Service, Version,
            served.Select(method => (PathOf(method.Name), ToldOperations.Operation(schemas.Of(method.Sent)!, schemas.Of(method.Received)!, ToldOperations.Json))),
            new JsonObject(served.SelectMany(method => method.Types).Distinct().Select(type => KeyValuePair.Create(type, (JsonNode?)schemas.Component(type)))));
    }

    private TranslatedMethod Method(ProtoMethod method)
    {
        var (sent, received) = (Named(method.Sent.Type), Named(method.Received.Type));
        if (method.Sent.Stream || method.Received.Stream)
        {
            return new TranslatedMethod(method.Name) { Unserved = GapReason.StreamNotGenerated };
        }

        if (Reached([sent, received]) is not { } reached)
        {
            return new TranslatedMethod(method.Name) { Unserved = GapReason.TypeNotRead };
        }

        return GrpcSchemas.HasFields(sent!) && GrpcSchemas.HasFields(received!)
            ? new TranslatedMethod(method.Name) { Sent = sent!, Received = received!, Types = reached }
            : new TranslatedMethod(method.Name) { Unserved = GapReason.MessageWithoutFields };

        string? Named(string type) => GrpcSchemas.Named(types, Service, type);
    }

    /// <summary>The messages and the enumerations these types lead to, themselves included; none when one of them is in no file read.</summary>
    private IReadOnlyList<string>? Reached(IReadOnlyList<string?> from)
    {
        var reached = new HashSet<string>(StringComparer.Ordinal);
        var next = new Queue<string?>(from);
        while (next.TryDequeue(out var type))
        {
            if (type is null)
            {
                return null;
            }

            if (!GrpcSchemas.IsOfGoogle(type) && reached.Add(type))
            {
                NamedBy(type).ToList().ForEach(next.Enqueue);
            }
        }

        return [.. reached];
    }

    private IReadOnlyList<string?> NamedBy(string type)
    {
        if (!named.TryGetValue(type, out var known))
        {
            known = [.. (types.Message(type)?.Fields ?? []).Where(field => !GrpcFileTypes.IsScalar(field.Type)).Select(field => GrpcSchemas.Named(types, type, field.Type)).Distinct()];
            named[type] = known;
        }

        return known;
    }
}

/// <summary>A method of the service: what it takes and gives, by the full names of their types, and all those they lead to; or the reason it has no example.</summary>
internal sealed record TranslatedMethod(string Name)
{
    internal string Sent { get; init; } = string.Empty;

    internal string Received { get; init; } = string.Empty;

    internal IReadOnlyList<string> Types { get; init; } = [];

    /// <summary>Why no example of it is designed.</summary>
    internal GapReason? Unserved { get; init; }
}
