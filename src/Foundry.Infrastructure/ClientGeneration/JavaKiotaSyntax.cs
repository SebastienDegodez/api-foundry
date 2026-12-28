using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The names in Java: plain words joined by capitals (<c>paymentId</c>, <c>payment-methods</c> as <c>paymentMethods</c>); never a word of the language, of
/// <c>java.lang.Object</c> or of the generated code, to which Kiota adds a suffix, whatever their capitals.
/// </summary>
internal sealed partial class JavaKiotaSyntax : KiotaSyntax
{
    private static readonly HashSet<string> Reserved = new(
        ("abstract assert boolean break byte case catch char class const continue default do double else enum extends false final finally float for goto if implements import "
            + "instanceof int interface long native new null package private protected public return short static strictfp super switch synchronized this throw throws transient "
            + "true try void volatile while baserequestbuilder bigdecimal clone collection equals finalize getclass hashcode hashmap inputstream map multipartbody notify "
            + "notifyall object objects tostring wait get post put patch delete head options withurl").Split(' '),
        StringComparer.OrdinalIgnoreCase);

    public override string? Segment(string segment) => Name(segment) is { } name ? "." + name + "()" : null;

    public override string? Indexed(IReadOnlyList<string> names, KiotaIndexer indexer, string example) =>
        names is [var single] && Name(single) is { } name && Value(indexer, example) is { } value ? ".by" + Capitalised(name) + "(" + value + ")" : null;

    public override string Method(string verb) => verb;

    public override string? Model(string schema) => Plain().IsMatch(schema) && !Reserved.Contains(schema) ? Capitalised(schema) : null;

    public override bool IsModel(YamlMappingNode contract, YamlMappingNode component) => new ObjectSchema(contract).Is(component);

    private static string? Name(string name) => Words().IsMatch(name) && Joined(name) is var joined && !Reserved.Contains(joined) ? joined : null;

    private static string Joined(string name) => Hyphen().Replace(name, found => found.Value[1..].ToUpperInvariant());

    private static string Capitalised(string name) => char.ToUpperInvariant(name[0]) + name[1..];

    private static string? Value(KiotaIndexer indexer, string example) => indexer switch
    {
        KiotaIndexer.Text => "\"" + Escaped.Java(example) + "\"",
        KiotaIndexer.Whole => indexer.Value(example),
        KiotaIndexer.LongWhole => indexer.Value(example) is { } whole ? whole + "L" : null,
        _ => null,
    };

    [GeneratedRegex(@"\A[A-Za-z][a-z0-9]*(?:[A-Z][a-z0-9]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Plain();

    [GeneratedRegex(@"\A[a-z][a-z0-9]*(?:-[a-z][a-z0-9]*|[A-Z][a-z0-9]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Words();

    [GeneratedRegex("-[a-z]", RegexOptions.CultureInvariant)]
    private static partial Regex Hyphen();
}
