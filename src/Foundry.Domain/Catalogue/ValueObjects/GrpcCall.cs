using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The call of a gRPC method to copy (FR-103, FR-105): an example of its message, and a <c>grpcurl</c> command that sends it.
/// </summary>
public sealed record GrpcCall
{
    /// <summary>The values an example holds at most.</summary>
    private const int MostValues = 500;

    /// <summary>The messages, the lists and the maps an example holds within one another at most: JSON is written on 64 levels.</summary>
    private const int MostLevels = 62;

    private static readonly JsonSerializerOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly JsonSerializerOptions Indented = new(Compact) { WriteIndented = true, NewLine = "\n" };

    private readonly JsonNode message;

    private GrpcCall(JsonNode message, string path)
    {
        this.message = message;
        Path = path;
    }

    /// <summary>The method as a client calls it (<c>acme.payments.v1.RefundService/CreateRefund</c>).</summary>
    public string Path { get; }

    /// <summary>The example of the message sent, as JSON.</summary>
    public string Message() => message.ToJsonString(Indented);

    /// <summary>The call of this method; none when nobody holds its message, or when an example of it would be too large.</summary>
    public static GrpcCall? Of(GrpcTypes types, GrpcServiceName service, GrpcMethod method)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(method);
        var allowance = new ExampleAllowance(MostValues, MostLevels);
        var example = new GrpcSample(new GrpcCrossing(types), allowance).Of(method.Exchange.Sent.Type);
        return example is null || allowance.IsExceeded() ? null : new(example, service.PathOf(method.Name()));
    }

    /// <summary>The call as a command to copy.</summary>
    public string CommandTo(GrpcMockAddress? mock) => GrpcCommand.Of(mock, Path, message.ToJsonString(Compact));
}
