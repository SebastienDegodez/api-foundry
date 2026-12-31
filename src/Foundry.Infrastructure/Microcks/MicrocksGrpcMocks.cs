using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Design.Published;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The examples of a gRPC service in <c>GET /api/services/{name}:{version}?messages=true</c>, and what the mock of Microcks 1.16.0 answers to the
/// message of each. A method whose message holds simple values alone is served by <c>QUERY_ARGS</c>: the values of the fields received, by their JSON
/// name, are compared with those the example was imported with. The mock never says it recognises none: it then answers with an example without
/// criteria, else with the first. A method without a dispatcher always gives the same one; any other dispatcher was set by a person. A parameter the
/// method requires is not checked, unlike REST and GraphQL. A status is a gRPC one: 0 and those of HTTP are a success, any other the error it names,
/// the response being its text. Read: the first fifty examples of a method, and half a million characters for the service; those beyond are counted.
/// </summary>
internal sealed class MicrocksGrpcMocks(MicrocksGrpcContract? contract)
{
    private const int MostOfAMethod = 50;

    /// <summary>What a page can show, as for the examples of the other protocols, taken before any example is read.</summary>
    private const long MostCharacters = 500_000;

    /// <summary>The characters of a name at most: beside each example, a page may name the one the mock gives instead.</summary>
    private const int LongestName = 500;

    private long taken;

    internal static IReadOnlyList<GrpcMethodMock> Of(JsonTree held, string service, string? descriptor)
    {
        var operations = held.Path("service").Path("operations").Elements().Select(operation => new MicrocksGrpcMethod(operation)).Where(method => method.Name.Length > 0);
        List<(MicrocksGrpcMethod Method, List<MicrocksGrpcExample> Examples)> methods =
            [.. operations.Select(method => (method, held.Path("messagesMap").Path(method.Name).Elements().Select(pair => new MicrocksGrpcExample(pair)).Where(example => example.Name.Length > 0).ToList()))];
        var mocks = new MicrocksGrpcMocks(methods.Exists(method => method.Examples.Count > 0) ? MicrocksGrpcContract.Of(service, descriptor) : null);
        return [.. methods.Select(method => mocks.Mock(method.Method, method.Examples))];
    }

    private GrpcMethodMock Mock(MicrocksGrpcMethod method, List<MicrocksGrpcExample> all)
    {
        List<MicrocksGrpcExample> shown = [.. all.Take(MostOfAMethod).Where(Fits)];
        var answers = new MicrocksGrpcAnswers(method, contract?.Method(method.Name), all, shown);
        return new GrpcMethodMock(method.Name, answers.Choice, [.. shown.Select(answers.Published)]) { Compared = answers.Compared, LeftOut = all.Count - shown.Count };
    }

    /// <summary>Whether the example still fits, counted when it does: one too large leaves room for a smaller one.</summary>
    private bool Fits(MicrocksGrpcExample example)
    {
        var weight = (long)example.Name.Length + example.Request.Length + example.Response.Length;
        if (example.Name.Length > LongestName || taken + weight > MostCharacters)
        {
            return false;
        }

        taken += weight;
        return true;
    }
}

/// <summary>What the mock of a method answers to the message of each of its examples, chosen among all that Microcks holds.</summary>
internal sealed class MicrocksGrpcAnswers
{
    private readonly MicrocksGrpcMethod method;
    private readonly GrpcMethodContract? contract;
    private readonly IReadOnlyList<MicrocksGrpcExample> all;
    private readonly HashSet<MicrocksGrpcExample> shown;

    /// <summary>The first of each criteria, and of each name.</summary>
    private readonly Dictionary<string, MicrocksGrpcExample> found;
    private readonly Dictionary<string, MicrocksGrpcExample> named;
    private readonly Dictionary<MicrocksGrpcExample, GrpcFit> responses = [];

    internal MicrocksGrpcAnswers(MicrocksGrpcMethod method, GrpcMethodContract? contract, IReadOnlyList<MicrocksGrpcExample> all, IEnumerable<MicrocksGrpcExample> shown)
    {
        (this.method, this.contract, this.all, this.shown) = (method, contract, all, [.. shown]);
        found = all.Where(example => example.Criteria is not null).DistinctBy(example => example.Criteria).ToDictionary(example => example.Criteria!, StringComparer.Ordinal);
        named = all.DistinctBy(example => example.Name).ToDictionary(example => example.Name, StringComparer.Ordinal);
        var compared = method.Fields is { Count: > 0 } fields ? contract?.Compared(fields) : [];
        Compared = compared ?? [];
        Choice = compared switch
        {
            _ when method.Fields is null => GrpcMockChoice.Untold,
            null => GrpcMockChoice.Untold,
            { Count: 0 } => GrpcMockChoice.Same,
            _ => GrpcMockChoice.Fields,
        };
    }

    internal GrpcMockChoice Choice { get; }

    /// <summary>The fields whose values it compares: those whose name in the contract is the one they have in JSON, a list aside.</summary>
    internal IReadOnlyList<string> Compared { get; }

    internal GrpcMockExample Published(MicrocksGrpcExample example)
    {
        var (answer, given) = Answer(example);
        return new GrpcMockExample(example.Name, example.Request, example.Response, answer) { Error = example.Error, Given = given };
    }

    private (GrpcMockAnswer Answer, string? Given) Answer(MicrocksGrpcExample example)
    {
        using var request = GrpcJsonText.Sent(example.Request);
        if (request.Several.Count > 0)
        {
            return (ToSeveral(request), null);
        }

        var fit = contract is null ? request.AsObject() : contract.FitOfSent(request);
        if (fit != GrpcFit.Follows || contract is null || Choice == GrpcMockChoice.Untold)
        {
            return (fit == GrpcFit.Breaks ? GrpcMockAnswer.Unsent : GrpcMockAnswer.Untold, null);
        }

        // An example left out is not read: what the mock makes of its response is not known.
        if (ChosenFor(request) is not { } chosen || !shown.Contains(chosen))
        {
            return (GrpcMockAnswer.Untold, null);
        }

        return ResponseOf(chosen) switch
        {
            GrpcFit.Breaks => (GrpcMockAnswer.Failed, null),
            GrpcFit.Unsure => (GrpcMockAnswer.Untold, null),
            _ => ReferenceEquals(chosen, example) ? (GrpcMockAnswer.Itself, null) : (GrpcMockAnswer.Another, chosen.Name),
        };
    }

    /// <summary>
    /// What several messages receive: a method that takes one is sent none, and the mock of one that takes a stream answers the error
    /// <c>Internal: Too many requests</c>, whatever its examples.
    /// </summary>
    private GrpcMockAnswer ToSeveral(GrpcJsonText request)
    {
        if (contract is { TakesAStream: false })
        {
            return GrpcMockAnswer.Unsent;
        }

        return request.FitOfEach(contract is null ? GrpcJsonText.Object : contract.FitOfSent) switch
        {
            GrpcFit.Breaks => GrpcMockAnswer.Unsent,
            GrpcFit.Follows when contract is not null => GrpcMockAnswer.Failed,
            _ => GrpcMockAnswer.Untold,
        };
    }

    /// <summary>The example the mock chooses for this message; none when Foundry does not know how Microcks writes one of its values.</summary>
    private MicrocksGrpcExample? ChosenFor(GrpcJsonText request)
    {
        var criteria = method.Fields!.Count == 0 ? new GrpcCriteria(true, null) : contract!.CriteriaOf(request, method.Fields);
        if (!criteria.IsKnown)
        {
            return null;
        }

        var recognised = criteria.Value is { } value ? found.GetValueOrDefault(value) ?? named.GetValueOrDefault(value) : all.FirstOrDefault(example => example.Criteria is null);
        return recognised ?? all[0];
    }

    /// <summary>Whether the mock can give the response of this example: the text of an error always, any other when it follows the contract; a value Microcks computes is not known.</summary>
    private GrpcFit ResponseOf(MicrocksGrpcExample example)
    {
        if (!responses.TryGetValue(example, out var fit))
        {
            responses[example] = fit = Read(example);
        }

        return fit;
    }

    private GrpcFit Read(MicrocksGrpcExample example)
    {
        if (example.Response.Contains("{{", StringComparison.Ordinal))
        {
            return GrpcFit.Unsure;
        }

        if (example.Error is not null)
        {
            return GrpcFit.Follows;
        }

        using var response = GrpcJsonText.Received(example.Response);
        return contract!.FitOfReceived(response);
    }
}

/// <summary>A method as Microcks serves it.</summary>
internal sealed partial class MicrocksGrpcMethod(JsonTree operation)
{
    private const string ByFields = "QUERY_ARGS";

    internal string Name { get; } = operation.Path("name").AsText(string.Empty);

    /// <summary>
    /// The fields its rules name as Microcks writes them (<c>id &amp;&amp; page</c>), none without dispatcher; null for any other writing, and for a
    /// dispatcher a person set.
    /// </summary>
    internal IReadOnlySet<string>? Fields { get; } = FieldsOf(operation);

    private static HashSet<string>? FieldsOf(JsonTree operation)
    {
        var dispatcher = operation.Path("dispatcher").AsText(string.Empty);
        if (dispatcher != ByFields)
        {
            return dispatcher.Length == 0 ? [] : null;
        }

        var named = operation.Path("dispatcherRules").AsText(string.Empty).Split("&&", StringSplitOptions.TrimEntries);
        return Array.TrueForAll(named, Named().IsMatch) ? named.ToHashSet(StringComparer.Ordinal) : null;
    }

    [GeneratedRegex(@"^[_A-Za-z][_0-9A-Za-z]*\z")]
    private static partial Regex Named();
}

/// <summary>A named pair of a message and its response.</summary>
internal sealed class MicrocksGrpcExample(JsonTree pair)
{
    /// <summary>The statuses of gRPC, by their code.</summary>
    private static readonly string[] Statuses =
    [
        "OK", "CANCELLED", "UNKNOWN", "INVALID_ARGUMENT", "DEADLINE_EXCEEDED", "NOT_FOUND", "ALREADY_EXISTS", "PERMISSION_DENIED", "RESOURCE_EXHAUSTED", "FAILED_PRECONDITION",
        "ABORTED", "OUT_OF_RANGE", "UNIMPLEMENTED", "INTERNAL", "UNAVAILABLE", "DATA_LOSS", "UNAUTHENTICATED",
    ];

    internal string Name { get; } = pair.Path("name").AsText(pair.Path("request").Path("name").AsText(string.Empty));

    /// <summary>Its message; the empty one when the example gives none, which is what a client then sends.</summary>
    internal string Request { get; } = pair.Path("request").Path("content").AsText(string.Empty) is { Length: > 0 } content ? content : "{}";

    internal string Response { get; } = pair.Path("response").Path("content").AsText(string.Empty);

    /// <summary>What Microcks finds the example by; none when its method had no dispatcher as it was imported.</summary>
    internal string? Criteria { get; } = pair.Path("response").Path("dispatchCriteria") is { IsTextual: true } criteria ? criteria.AsText() : null;

    /// <summary>The gRPC status of its response; none for a success.</summary>
    internal string? Error { get; } = ErrorOf(pair.Path("response").Path("status").AsText("0"));

    private static string? ErrorOf(string status)
    {
        if (!int.TryParse(status, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var code))
        {
            return status.Trim() == "0" ? null : "UNKNOWN";
        }

        return code is 0 or (>= 200 and < 600) ? null : Statuses.ElementAtOrDefault(code) ?? "UNKNOWN";
    }
}
