using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The mock of a method of a gRPC service as the catalogue keeps it beside the contract: the method, how the mock chooses its answer
/// (<c>fields</c>, <c>same</c>, <c>untold</c>), and the examples a page can show. The shape is the one stored: its property names and their
/// order are the stored JSON, which must not change.
/// </summary>
public sealed record CatalogueGrpcMock(string Method, string Dispatch, IReadOnlyList<CatalogueGrpcExample> Examples)
{
    /// <summary>The ways to choose as they are kept.</summary>
    internal static readonly IReadOnlyDictionary<string, GrpcDispatch> Dispatches = new Dictionary<string, GrpcDispatch>(StringComparer.Ordinal)
    {
        ["fields"] = GrpcDispatch.Fields,
        ["same"] = GrpcDispatch.Same,
        ["untold"] = GrpcDispatch.Untold,
    };

    /// <summary>The fields whose values the mock compares; none when it compares none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Compared { get; init; }

    /// <summary>How many examples Foundry left out: Microcks holds more than a page can show.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int LeftOut { get; init; }

    /// <summary>A way kept by a later version is one Foundry does not know.</summary>
    internal GrpcDispatch ToDispatch() => Dispatches.GetValueOrDefault(Dispatch, GrpcDispatch.Untold);
}

/// <summary>
/// An example of a method of a gRPC service: its name, its message and its response as JSON, as Microcks holds them, and what the mock answers to
/// this message (<c>itself</c>, <c>another</c>, <c>failed</c>, <c>unsent</c>, <c>untold</c>).
/// </summary>
public sealed record CatalogueGrpcExample(string Name, string Request, string Response, string Answered)
{
    /// <summary>The answers as they are kept.</summary>
    internal static readonly IReadOnlyDictionary<string, GrpcAnswered> Answers = new Dictionary<string, GrpcAnswered>(StringComparer.Ordinal)
    {
        ["itself"] = GrpcAnswered.Itself,
        ["another"] = GrpcAnswered.Another,
        ["failed"] = GrpcAnswered.Failed,
        ["unsent"] = GrpcAnswered.Unsent,
        ["untold"] = GrpcAnswered.Untold,
    };

    /// <summary>The gRPC status of its response (<c>NOT_FOUND</c>), which is then the text of the error; none for a success.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Error { get; init; }

    /// <summary>The example the mock answers with instead; none unless it is another.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Given { get; init; }

    /// <summary>The call of the domain; an answer kept by a later version is one Foundry does not know.</summary>
    internal GrpcExampleCall ToCall() => new(Request, Answers.GetValueOrDefault(Answered, GrpcAnswered.Untold));
}
