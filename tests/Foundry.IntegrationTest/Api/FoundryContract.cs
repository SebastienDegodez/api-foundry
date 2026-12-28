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

    internal bool TakesABody(string method, string path) => Operation(method, path).ContainsKey("requestBody");

    internal bool TakesTheHeader(string method, string path, string name) =>
        Operation(method, path).TryGetValue("parameters", out var parameters)
        && ((List<object>)parameters).Select(Referred).Any(one => one["in"].Equals("header") && one["name"].Equals(name));

    private static IReadOnlyList<string> Ways(List<object> access) =>
        access.Count == 0 ? [NoSignIn] : [.. access.Select(way => Of(way).Count == 0 ? NoSignIn : string.Join(" and ", Of(way).Keys))];

    private static string[] ContentOf(Dictionary<object, object> answer) =>
        answer.TryGetValue("content", out var content) ? [.. Of(content).Keys.Cast<string>()] : [];

    private Dictionary<object, object> Referred(object node) =>
        Of(node).TryGetValue("$ref", out var place) ? place.ToString()!.Split('/')[1..].Aggregate(document, (at, name) => Of(at[name])) : Of(node);

    private Dictionary<object, object> Operation(string method, string path) => Of(Of(Of(document["paths"])[path])[method.ToLowerInvariant()]);

    private static Dictionary<object, object> Of(object node) => (Dictionary<object, object>)node;
}
