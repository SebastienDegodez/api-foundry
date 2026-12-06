namespace Foundry.Infrastructure.ApiExamples;

/// <summary>A node of the document the writer emits: what Jackson's <c>ObjectNode</c> tree is to its YAML generator.</summary>
internal abstract class EmittedNode;

/// <summary>A scalar: its text, and how Jackson writes it (<see cref="ScalarStyle"/>).</summary>
internal sealed class EmittedScalar(string text, ScalarStyle style) : EmittedNode
{
    internal string Text { get; } = text;

    internal ScalarStyle Style { get; } = style;

    /// <summary>A number, a boolean or <c>null</c>: always plain.</summary>
    internal static EmittedScalar Plain(string text) => new(text, ScalarStyle.Plain);
}

/// <summary>
/// An object: its members in order, a name written twice keeping its first place and its last value (<c>ObjectNode.set</c>).
/// </summary>
internal sealed class EmittedMapping : EmittedNode
{
    private readonly List<KeyValuePair<string, EmittedNode>> members = [];

    internal IReadOnlyList<KeyValuePair<string, EmittedNode>> Members => members;

    internal EmittedNode? Get(string name) => members.FirstOrDefault(member => member.Key == name).Value;

    internal EmittedMapping Set(string name, EmittedNode value)
    {
        var at = members.FindIndex(member => member.Key == name);
        if (at < 0)
        {
            members.Add(KeyValuePair.Create(name, value));
            return this;
        }

        members[at] = KeyValuePair.Create(name, value);
        return this;
    }

    /// <summary>The object named <paramref name="name"/>, created when there is none (<c>ObjectNode.putObject</c> of a new name).</summary>
    internal EmittedMapping Object(string name)
    {
        var created = new EmittedMapping();
        Set(name, created);
        return created;
    }
}

/// <summary>An array.</summary>
internal sealed class EmittedSequence(IReadOnlyList<EmittedNode> items) : EmittedNode
{
    internal IReadOnlyList<EmittedNode> Items { get; } = items;
}

/// <summary>How a scalar is asked to be written, before the emitter decides what it can be.</summary>
internal enum ScalarStyle
{
    Plain,
    DoubleQuoted,
    Literal,
}
