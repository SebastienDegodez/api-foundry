using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// How the client Kiota generates in a language writes a call: the names it gives the segments of a path, its parameters, its methods and its
/// models. A name the pinned Kiota is not known to write in one way is none, so that no test calls what may not be there.
/// </summary>
internal abstract class KiotaSyntax
{
    public static KiotaSyntax CSharp { get; } = new CSharpKiotaSyntax();

    public static KiotaSyntax Python { get; } = new PythonKiotaSyntax();

    /// <summary>The request builder of a literal segment: <c>.Payments</c>, <c>.payments</c>.</summary>
    public abstract string? Segment(string segment);

    /// <summary>The request builder of a parameter given this example, named so by the paths that share it: <c>["pay_31Fz9c"]</c>, <c>.by_payment_id("pay_31Fz9c")</c>.</summary>
    public abstract string? Indexed(IReadOnlyList<string> names, KiotaIndexer indexer, string example);

    /// <summary>The method of this verb: <c>PostAsync</c>, <c>post</c>.</summary>
    public abstract string Method(string verb);

    /// <summary>The class of the model of this schema.</summary>
    public abstract string? Model(string schema);

    /// <summary>Whether Kiota is known to write a class of its own for a component that declares this.</summary>
    public virtual bool IsModel(YamlMappingNode component) => true;

    private sealed class CSharpKiotaSyntax : KiotaSyntax
    {
        public override string Segment(string segment) => "." + NominalCall.Symbol(segment);

        public override string? Indexed(IReadOnlyList<string> names, KiotaIndexer indexer, string example) => indexer.Value(example) is { } value ? "[" + value + "]" : null;

        public override string Method(string verb) => char.ToUpperInvariant(verb[0]) + verb[1..] + "Async";

        public override string Model(string schema) => NominalCall.Symbol(schema);
    }
}

/// <summary>
/// The names in Python: words in lower case joined by <c>_</c>, only those of plain words (<c>paymentId</c>, <c>payment-methods</c>), as Kiota splits a run of
/// capitals its own way; and never a word of the language or of the request builders, which Kiota writes otherwise.
/// </summary>
internal sealed partial class PythonKiotaSyntax : KiotaSyntax
{
    private static readonly string[] Reserved =
    [
        .. ("and as assert async await break class continue def del elif else except false finally for from global if import in is lambda none nonlocal not or pass raise return true "
            + "try while with yield dict list property self get post put patch delete head options with_url request_adapter path_parameters url_template base_request_builder").Split(' '),
    ];

    public override string? Segment(string segment) => Name(segment) is { } name && !Reserved.Contains(name) ? "." + name : null;

    public override string? Indexed(IReadOnlyList<string> names, KiotaIndexer indexer, string example) =>
        names is [var single] && Name(single) is { } name && !Reserved.Contains(name) && Value(indexer, example) is { } value ? ".by_" + name + "(" + value + ")" : null;

    public override string Method(string verb) => verb;

    public override string? Model(string schema) => Plain().IsMatch(schema) && !Reserved.Contains(ModuleOf(schema)) ? char.ToUpperInvariant(schema[0]) + schema[1..] : null;

    /// <summary>An object: neither a choice between schemas nor a list of values, which Kiota writes as a wrapper or as an enumeration.</summary>
    public override bool IsModel(YamlMappingNode component)
    {
        var members = component.Children.Keys.OfType<YamlScalarNode>().Select(key => key.Value).ToHashSet();
        var typed = !component.Children.TryGetValue(new YamlScalarNode("type"), out var type) || type is YamlScalarNode;
        return typed && members.Overlaps(["type", "properties", "allOf", "$ref"]) && !members.Overlaps(["oneOf", "anyOf", "enum"]);
    }

    /// <summary>The module of this model: <c>refund_request</c>.</summary>
    public static string ModuleOf(string symbol) => Capital().Replace(symbol, found => (found.Index == 0 ? string.Empty : "_") + found.Value.ToLowerInvariant());

    private static string? Name(string name) => Words().IsMatch(name) ? ModuleOf(name.Replace('-', '_')) : null;

    private static string? Value(KiotaIndexer indexer, string example) => indexer switch
    {
        KiotaIndexer.Text => "\"" + Escaped.CSharp(example) + "\"",
        KiotaIndexer.Whole or KiotaIndexer.LongWhole => indexer.Value(example),
        _ => null,
    };

    [GeneratedRegex(@"\A[A-Za-z][a-z0-9]*(?:[A-Z][a-z0-9]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Plain();

    [GeneratedRegex(@"\A[a-z][a-z0-9]*(?:[-_][a-z][a-z0-9]*|[A-Z][a-z0-9]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Words();

    [GeneratedRegex("[A-Z]", RegexOptions.CultureInvariant)]
    private static partial Regex Capital();
}
