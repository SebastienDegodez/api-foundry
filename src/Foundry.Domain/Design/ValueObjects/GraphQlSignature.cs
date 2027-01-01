using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What a query or a mutation is called with: its key (<c>QUERY film</c>) and its arguments.</summary>
public sealed record GraphQlSignature(OperationKey Key, ValueList<GraphQlArgument> Arguments)
{
    private const char Space = ' ';

    /// <summary>The field of the root type it calls (<c>film</c>).</summary>
    internal string Name() => Key.Value[(Key.Value.IndexOf(Space, StringComparison.Ordinal) + 1)..];

    /// <summary>The root type it is a field of (<c>Query</c>).</summary>
    internal string Root() => Key.Value[0] + Verb()[1..];

    internal string Verb() => Key.Value[..Key.Value.IndexOf(Space, StringComparison.Ordinal)].ToLowerInvariant();

    /// <summary>Whether the mock compares each of its arguments: with none, or one it does not compare, it always gives the first example.</summary>
    internal bool IsCompared() => Arguments.Count > 0 && Arguments.All(argument => argument.Type.Compared);

    /// <summary>Whether it has each of these arguments.</summary>
    internal bool Declares(IEnumerable<AskedArgument> asked) => asked.All(given => Arguments.Any(argument => argument.Name == given.Name));

    /// <summary>The value of each argument a call has, in the order of the schema: the one it gives, else the default of the schema.</summary>
    internal ExampleValue Given(IReadOnlyList<AskedArgument> asked) => new("{" + string.Join(',', Arguments
        .Select(argument => (argument.Name, Value: asked.FirstOrDefault(given => given.Name == argument.Name)?.Value ?? argument.Type.Declared.Default))
        .Where(argument => argument.Value is not null).Select(argument => JsonText.Quoted(argument.Name) + ":" + argument.Value!.Json)) + "}");

    /// <summary>The variables a query declares for these arguments and for those it requires, even left to complete (<c>($id: ID!)</c>); empty for none.</summary>
    internal string Declared(IReadOnlySet<string> given) => Each(given, argument => "$" + argument.Name + ": " + argument.Type.Text());

    /// <summary>The arguments these variables and the required ones give (<c>(id: $id)</c>); empty for none.</summary>
    internal string Passed(IReadOnlySet<string> given) => Each(given, argument => argument.Name + ": $" + argument.Name);

    private string Each(IReadOnlySet<string> given, Func<GraphQlArgument, string> written) =>
        string.Join(", ", Arguments.Where(argument => given.Contains(argument.Name) || argument.Type.IsRequired()).Select(written)) is { Length: > 0 } joined ? "(" + joined + ")" : string.Empty;
}
