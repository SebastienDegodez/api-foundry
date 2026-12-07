using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The scalar values of a designed example, as those of a named example of the contract are read (E3.8): its parameters by
/// name, its success body by JSON pointer, objects followed to a depth of <see cref="Deepest"/>, arrays not read.
/// </summary>
internal static class DesignedScalars
{
    internal const int Deepest = 16;

    internal static NamedExample Of(Example example)
    {
        var parameters = new OrderedDictionary<string, string>();
        example.Request().Parameters.ForEach((name, value) => parameters[name] = value.Text());
        var body = new OrderedDictionary<string, string>();
        if (example.Response().Payload?.Body is { } json)
        {
            Flatten("", json.Json, body, 0);
        }

        return new NamedExample(example.Name(), new ExampleScalars(parameters, body));
    }

    private static void Flatten(string pointer, string json, OrderedDictionary<string, string> body, int depth)
    {
        var text = json.Trim();
        if (!text.StartsWith('{') && !text.StartsWith('['))
        {
            body[pointer] = new ExampleValue(text).Text();
            // Stryker disable once Statement : JsonMembers.Of of a text that is no object has no member, the loop then writes nothing
            return;
        }

        var members = JsonMembers.Of(text);
        var named = members.Names().Where(_ => depth < Deepest).Select(Unquoted)
            .Select(name => (Name: name, Value: members.Member(name))).Where(member => member.Value is not null);
        foreach (var member in named)
        {
            Flatten(pointer + "/" + Escaped(member.Name), member.Value!, body, depth + 1);
        }
    }

    private static string Unquoted(string quoted) => quoted[1..^1].Replace("\\\"", "\"").Replace("\\\\", "\\");

    private static string Escaped(string name) => name.Replace("~", "~0").Replace("/", "~1");
}
