using YamlDotNet.Serialization;

namespace Foundry.IntegrationTest.Api;

/// <summary>What the contract of the HTTP API of Foundry says of its operations, read as its text says it.</summary>
internal sealed class FoundryContract(Dictionary<object, object> document)
{
    /// <summary>The file the clients and the agents read.</summary>
    internal static string Path { get; } = System.IO.Path.Combine(AppContext.BaseDirectory, "ApiContract", "foundry-api.yaml");

    /// <summary>The way in of a caller who is not signed in.</summary>
    internal const string NoSignIn = "no sign-in";

    internal static FoundryContract Read() => new(new DeserializerBuilder().Build().Deserialize<Dictionary<object, object>>(File.ReadAllText(Path)));

    /// <summary>
    /// The ways into the operation, one of which is enough: the security scheme each asks, <see cref="NoSignIn"/> for none; null when the contract
    /// does not tell.
    /// </summary>
    internal IReadOnlyList<string>? AccessOf(string method, string path) =>
        Operation(method, path).TryGetValue("security", out var access) ? Ways((List<object>)access) : null;

    /// <summary>The types of content declared for the status, empty for an answer without content; null for a status not declared by its number.</summary>
    internal IReadOnlyCollection<string>? AnswerOf(string method, string path, string status) =>
        Of(Operation(method, path)["responses"]).TryGetValue(status, out var answer) ? ContentOf(Referred(answer)) : null;

    /// <summary>The headers declared for the status, none for a status not declared by its number.</summary>
    internal IReadOnlyCollection<string> HeadersOf(string method, string path, string status) =>
        Of(Operation(method, path)["responses"]).TryGetValue(status, out var answer) && Referred(answer).TryGetValue("headers", out var headers) ? [.. Of(headers).Keys.Cast<string>()] : [];

    /// <summary>The JSON the operation reads, then the JSON of each answer that succeeds; none for an operation without any.</summary>
    internal IEnumerable<ContractContent> JsonOf(string method, string path)
    {
        var operation = Operation(method, path);
        var read = operation.TryGetValue("requestBody", out var request) ? JsonIn(Of(request)).Select(schema => new ContractContent("read", "", schema)) : [];
        var answered = Of(operation["responses"]).Where(answer => answer.Key.ToString()!.StartsWith('2'))
            .SelectMany(answer => JsonIn(Referred(answer.Value)).Select(schema => new ContractContent("answered", answer.Key.ToString()!, schema)));
        return read.Concat(answered);
    }

    /// <summary>The contents the contract lets hold anything: an object without field, a list without row, each by its place.</summary>
    internal IEnumerable<string> UntoldIn(object schema, string place)
    {
        var told = Parts(schema);
        var types = told.Where(part => part.ContainsKey("type")).SelectMany(part => part["type"] is List<object> several ? several : [part["type"]]).ToHashSet();
        var untold = (types.Contains("object") && !told.Any(part => part.ContainsKey("properties") || part.ContainsKey("additionalProperties")))
            || (types.Contains("array") && !told.Any(part => part.ContainsKey("items")));
        return (untold ? [place] : Array.Empty<string>()).Concat(Below(told, place).SelectMany(field => UntoldIn(field.Value, field.Key)));
    }

    /// <summary>Each field of the content by its place (<c>.apis[].name</c>), the rows of a list under <c>[]</c>.</summary>
    internal IEnumerable<string> FieldsIn(object schema, string place) =>
        Below(Parts(schema), place).SelectMany(field => FieldsIn(field.Value, field.Key).Prepend(field.Key));

    /// <summary>The fields the contract says are always null in this content: nothing under them is ever served.</summary>
    internal IEnumerable<string> NeverFilledIn(object schema, string place) =>
        Below(Parts(schema), place).SelectMany(field => NeverFilledIn(field.Value, field.Key).Concat(IsNeverFilled(field.Value) ? [field.Key] : []));

    /// <summary>The operations of the contract, by their method and their path.</summary>
    internal IEnumerable<(string Method, string Path)> Operations() =>
        Of(document["paths"]).SelectMany(path => Of(path.Value).Keys.Where(key => key is not "parameters").Select(method => (method.ToString()!.ToUpperInvariant(), path.Key.ToString()!)));

    /// <summary>Each text and each list the operation receives, by its place: <c>path name</c>, <c>query api</c>, <c>json confirmed[]</c>, <c>form featurePaths</c>.</summary>
    internal IEnumerable<ReceivedInput> ReceivedBy(string method, string path)
    {
        var operation = Operation(method, path);
        var given = new[] { Of(Of(document["paths"])[path]), operation }.Where(one => one.ContainsKey("parameters")).SelectMany(one => (List<object>)one["parameters"]).Select(Referred);
        var sent = operation.TryGetValue("requestBody", out var body) ? Of(Referred(body)["content"]).Select(one => (Way: WayOf(one.Key.ToString()!), Schema: Of(one.Value)["schema"])) : [];
        return given.SelectMany(one => InputsIn(one["schema"], $"{one["in"]} {one["name"]}")).Concat(sent.SelectMany(one => InputsIn(one.Schema, one.Way).Select(input => input with { Place = input.Place.Replace(one.Way + ".", one.Way + " ", StringComparison.Ordinal) }))).DistinctBy(one => one.Place);
    }

    internal bool TakesABody(string method, string path) => Operation(method, path).ContainsKey("requestBody");

    internal bool TakesTheHeader(string method, string path, string name) =>
        Operation(method, path).TryGetValue("parameters", out var parameters)
        && ((List<object>)parameters).Select(Referred).Any(one => one["in"].Equals("header") && one["name"].Equals(name));

    /// <summary>The names of the parameters of the query the operation tells, the ones it needs or the ones it may do without.</summary>
    internal string[] QueryOf(string method, string path, bool required)
    {
        var operation = Operation(method, path);
        return
        [
            .. from one in new[] { Of(Of(document["paths"])[path]), operation }.Where(one => one.ContainsKey("parameters")).SelectMany(one => (List<object>)one["parameters"]).Select(Referred)
               where one["in"].Equals("query") && (one.TryGetValue("required", out var needed) && needed.ToString() == "true") == required
               select (string)one["name"],
        ];
    }

    /// <summary>The fields the JSON body of the operation needs; none when it takes none.</summary>
    internal string[] FieldsNeededBy(string method, string path) =>
        Operation(method, path).TryGetValue("requestBody", out var body) && Of(Referred(body)["content"]).TryGetValue("application/json", out var json)
            ? [.. Parts(Of(json)["schema"]).Where(part => part.ContainsKey("required")).SelectMany(part => (List<object>)part["required"]).Cast<string>().Distinct()]
            : [];

    private static string WayOf(string type) => type switch { "application/json" => "json", "multipart/form-data" => "form", _ => "file" };

    private IEnumerable<ReceivedInput> InputsIn(object schema, string place)
    {
        var told = Parts(schema);
        var received = ReceivedInput.Kinds.Where(kind => told.Any(part => part.ContainsKey("type") && TypesOf(part).Contains(kind)))
            .Select(kind => new ReceivedInput(place, kind, told));
        var fields = Below(told, place).Concat(told.Where(part => part.TryGetValue("additionalProperties", out var any) && any is Dictionary<object, object>).Select(part => KeyValuePair.Create(place + ".any", part["additionalProperties"])));
        return received.Concat(fields.SelectMany(field => InputsIn(field.Value, field.Key)));
    }

    private static List<object> TypesOf(Dictionary<object, object> part) => part["type"] as List<object> ?? [part["type"]];

    private static IReadOnlyList<string> Ways(List<object> access) =>
        access.Count == 0 ? [NoSignIn] : [.. access.Select(way => Of(way).Count == 0 ? NoSignIn : string.Join(" and ", Of(way).Keys))];

    private static string[] ContentOf(Dictionary<object, object> answer) =>
        answer.TryGetValue("content", out var content) ? [.. Of(content).Keys.Cast<string>()] : [];

    private static bool IsNeverFilled(object field) =>
        Of(field).TryGetValue("description", out var told) && told.ToString()!.StartsWith("Always null", StringComparison.Ordinal);

    private static IEnumerable<object> JsonIn(Dictionary<object, object> described) =>
        described.TryGetValue("content", out var content) ? Of(content).Where(one => one.Key.ToString()!.EndsWith("json", StringComparison.Ordinal)).Select(one => Of(one.Value)["schema"]) : [];

    /// <summary>The fields and the rows right under a place.</summary>
    private static IEnumerable<KeyValuePair<string, object>> Below(IEnumerable<Dictionary<object, object>> told, string place) =>
        told.SelectMany(part => (part.TryGetValue("properties", out var fields) ? Of(fields).Select(field => KeyValuePair.Create($"{place}.{field.Key}", field.Value)) : [])
            .Concat(part.TryGetValue("items", out var row) ? [KeyValuePair.Create($"{place}[]", row)] : []));

    /// <summary>The schema and those it refers to or is made of.</summary>
    private IReadOnlyList<Dictionary<object, object>> Parts(object schema)
    {
        var told = Referred(schema);
        string[] made = ["allOf", "anyOf", "oneOf"];
        return [told, .. made.Where(told.ContainsKey).SelectMany(way => (List<object>)told[way]).SelectMany(Parts)];
    }

    private Dictionary<object, object> Referred(object node) =>
        Of(node).TryGetValue("$ref", out var place) ? place.ToString()!.Split('/')[1..].Aggregate(document, (at, name) => Of(at[name])) : Of(node);

    private Dictionary<object, object> Operation(string method, string path) => Of(Of(Of(document["paths"])[path])[method.ToLowerInvariant()]);

    private static Dictionary<object, object> Of(object node) => (Dictionary<object, object>)node;
}

/// <summary>A content of an operation: whether the host reads it or answers it, the status it is answered with, and its schema.</summary>
internal sealed record ContractContent(string Use, string Status, object Schema);

/// <summary>A text, a list or a map an operation receives, and what the contract says of its size.</summary>
internal sealed record ReceivedInput(string Place, string Kind, IReadOnlyList<Dictionary<object, object>> Told)
{
    /// <summary>The types a caller makes as long as they want.</summary>
    internal static string[] Kinds { get; } = ["string", "array"];

    /// <summary>The most characters, or items.</summary>
    internal int? Most => Told.Select(part => part.GetValueOrDefault(Kind == "array" ? "maxItems" : "maxLength")).FirstOrDefault(most => most is not null) is { } most
        ? int.Parse(most.ToString()!, System.Globalization.CultureInfo.InvariantCulture)
        : null;

    /// <summary>Whether its values are all of a known size: a list of values, a date, an identifier, a digest; or a file, whose size is the one of the whole form.</summary>
    internal bool IsOfAKnownSize => Kind == "string" && Told.Any(part => part.ContainsKey("enum") || part.ContainsKey("const")
        || (part.TryGetValue("format", out var format) && format is "uuid" or "date" or "date-time" or "binary")
        || (part.TryGetValue("pattern", out var pattern) && !pattern.ToString()!.Contains('+') && !pattern.ToString()!.Contains('*')));
}
