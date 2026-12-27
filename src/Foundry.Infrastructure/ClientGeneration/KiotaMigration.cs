using System.Text.RegularExpressions;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using KiotaMember = Foundry.Infrastructure.ClientGeneration.KiotaCode.KiotaMember;
using KiotaType = Foundry.Infrastructure.ClientGeneration.KiotaCode.KiotaType;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Two clients Kiota wrote with the same filters, the one of the repository and the one of the version aimed at (FR-505): what
/// each breaking change touches of them, as Kiota named it, and the client the consumer's code is compiled against, made so
/// that the compiler tells everything the new version breaks. That client is the new one, with two additions, in the copy
/// Foundry compiles and nowhere else:
/// the types gone from it, kept but marked, as a type missing from a declaration would stop the compiler before it reads any
/// method; and <c>required</c> on each property the contract now requires, which Kiota writes as optional
/// (<c>string? CustomerId</c>), so that a call which does not give it no longer compiles.
/// </summary>
internal sealed class KiotaMigration(KiotaCode before, KiotaCode after)
{
    /// <summary>
    /// The rule under which the compiler reports a type gone from the client, wherever the consumer's code names it: that of
    /// <c>[Experimental]</c>, which C# reports in obsolete code too, unlike <c>[Obsolete]</c>.
    /// </summary>
    public const string Absent = "FoundryAbsent";

    private const string Generated = "[global::System.CodeDom.Compiler.GeneratedCode(";
    private const string Items = "[]";
    private const string Operation = "operation";
    private const string Success = "200";

    /// <summary>What this change touches; nothing when Kiota writes no name for it, as a header.</summary>
    public ChangeTrace TraceOf(ClassifiedChange change) => new(change, SymbolsOf(change).Distinct().ToValueList());

    /// <summary>
    /// The member of the client a guide of this change adds to a call or removes from it, by the full name of its type: a field of
    /// the body, or a parameter of the query, as the client that has it names it; none for a change of anything else.
    /// </summary>
    public (string Type, string Member)? MemberOf(ClassifiedChange change)
    {
        var location = change.Place.Part.Location;
        if (!change.Place.Part.IsInRequest() || location.Count < 2)
        {
            return null;
        }
        return new[] { after, before }.SelectMany(code => location[0] == "query"
            ? Parameters(code, change.Place.Operation.Address, location[1])
            : new[] { FieldOf(code, change) }.OfType<(KiotaType, KiotaMember)>()).Select(field => ((string, string)?)(field.Item1.Name, field.Item2.Name)).FirstOrDefault();
    }

    /// <summary>
    /// The members this version adds to the types of the client, by the full name of their type, optional ones included: a
    /// client tells them all, where the breaking changes only hold those that are required.
    /// </summary>
    public IEnumerable<(string Type, string Member)> Added() => after.Types.SelectMany(type =>
        type.Members.Select(member => member.Name).Except(before.Type(type.Name)?.Members.Select(member => member.Name) ?? []).Select(member => (type.Name, member)));

    /// <summary>The files of the client to compile the consumer against, by their path in its folder.</summary>
    public Dictionary<string, string> Files(IEnumerable<ClassifiedChange> breaking)
    {
        var files = before.Files.Where(file => !after.Files.ContainsKey(file.Key)).ToDictionary(file => file.Key, file => Marked(file.Value));
        var required = breaking.Where(change => change.RequiresAField()).Select(change => FieldOf(after, change)).OfType<(KiotaType Holder, KiotaMember Member)>()
            .GroupBy(field => field.Holder, field => field.Member.Name).ToList();
        foreach (var (path, text) in after.Files)
        {
            files[path] = required.Aggregate(text, (written, type) => Requiring(written, type.Key, [.. type.Distinct()]));
        }
        return files;
    }

    /// <summary>The file with each of its types marked.</summary>
    private static string Marked(string text) => text.Replace(Generated, "[global::System.Diagnostics.CodeAnalysis.Experimental(\"" + Absent + "\")]" + Generated, StringComparison.Ordinal);

    /// <summary>
    /// The file with these properties of the type required, and each construction of the type by Kiota giving them, so that only
    /// the consumer's are refused.
    /// </summary>
    private string Requiring(string text, KiotaType type, IReadOnlyList<string> properties)
    {
        var given = " { " + string.Join(", ", properties.Select(property => property + " = default!")) + " }";
        var written = after.Derived(type).Aggregate(text, (code, built) => code.Replace("new global::" + built.Name + "()", "new global::" + built.Name + "()" + given, StringComparison.Ordinal));
        return written.Contains("class " + type.Simple + " ", StringComparison.Ordinal) && written.Contains("namespace " + type.Name[..^(type.Simple.Length + 1)], StringComparison.Ordinal)
            ? properties.Aggregate(written, (code, property) => Regex.Replace(code, @"^(\s*public )(?!required )([^(\r\n]+ " + Regex.Escape(property) + @" \{ get; set; \})", "$1required $2", RegexOptions.Multiline | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(10)))
            : written;
    }

    private IEnumerable<ClientSymbol> SymbolsOf(ClassifiedChange change)
    {
        var address = change.Place.Operation.Address;
        var location = change.Place.Part.Location;
        return location switch
        {
            _ when location is [] or ["body"] => Call(address).Concat(Bodies(change).SelectMany(Gone)).Concat(location is [] ? Unreachable(address) : []),
            ["query", var name, ..] => Query(address, name),
            ["body", ..] => new[] { before, after }.SelectMany(code => Field(code, change)),
            _ => [],
        };
    }

    /// <summary>The methods that call the operation, or make its request.</summary>
    private IEnumerable<ClientSymbol> Call(OperationAddress address) => before.BuilderOf(address.Path) is { } builder
        ? [new ClientSymbol(builder.Simple, MethodOf(address)), new ClientSymbol(builder.Simple, "To" + VerbOf(address) + "RequestInformation")]
        : [];

    /// <summary>The types of what is sent and answered: of the operation when it is the operation that changed, else of the part that did.</summary>
    private IEnumerable<string?> Bodies(ClassifiedChange change)
    {
        var (builder, part, method) = (before.BuilderOf(change.Place.Operation.Address.Path), change.Place.Part, MethodOf(change.Place.Operation.Address));
        var whole = change.What.Fact.Kind == Operation;
        return
        [
            whole || part.IsInRequest() ? builder?.BodyOf(method) : null,
            whole ? builder?.AnswerOf(method, Success) : part.IsInRequest() ? null : builder?.AnswerOf(method, part.Part),
        ];
    }

    /// <summary>The types this one led to that the new client no longer has.</summary>
    private IEnumerable<ClientSymbol> Gone(string? type) => before.Reached(type).Where(reached => after.Type(reached.Name) is null).Select(reached => new ClientSymbol(reached.Simple, string.Empty));

    /// <summary>What led to the operation and no longer does: the properties and the indexers gone from the builders above it.</summary>
    private IEnumerable<ClientSymbol> Unreachable(OperationAddress address)
    {
        var steps = address.Path.Split('/');
        var above = Enumerable.Range(1, steps.Length - 1).Select(depth => string.Join('/', steps[..^(depth - 1)])).Select(before.BuilderOf).OfType<KiotaType>().Where(builder => after.Type(builder.Name) is null).ToList();
        return above.SelectMany(gone => before.Types.Where(type => after.Type(type.Name) is not null && type.Text.Contains("global::" + gone.Name + " ", StringComparison.Ordinal))
            .Select(holder => new ClientSymbol(holder.Simple, holder.Members.FirstOrDefault(member => member.Type == gone.Name)?.Name ?? string.Empty))
            .Append(new ClientSymbol(gone.Simple, string.Empty)));
    }

    private IEnumerable<ClientSymbol> Query(OperationAddress address, string name) =>
        new[] { before, after }.SelectMany(code => Parameters(code, address, name)).Select(parameter => new ClientSymbol(parameter.Holder.Simple, parameter.Member.Name));

    /// <summary>The parameter of the query of this operation, as this client names it.</summary>
    private static IEnumerable<(KiotaType Holder, KiotaMember Member)> Parameters(KiotaCode code, OperationAddress address, string name) =>
        code.Types.Where(type => code.BuilderOf(address.Path) is { } builder && type.Simple == builder.Simple + VerbOf(address) + "QueryParameters")
            .SelectMany(type => type.Members.Where(member => string.Equals(member.Wire, name, StringComparison.OrdinalIgnoreCase)).Select(member => (type, member)));

    /// <summary>A field of the body: its property, the value of its enumeration when that is what changed, and the types only it led to.</summary>
    private IEnumerable<ClientSymbol> Field(KiotaCode code, ClassifiedChange change)
    {
        if (FieldOf(code, change) is not { } field)
        {
            return [];
        }
        var value = change.What.Fact.Value;
        if (change.What.Fact.Kind == "enum-value" && code.Type(field.Member.Type) is { } enumeration)
        {
            return enumeration.Members.Where(member => member.Wire == value).Select(member => new ClientSymbol(enumeration.Simple, member.Name));
        }
        return Gone(field.Member.Type).Prepend(new ClientSymbol(field.Holder.Simple, field.Member.Name));
    }

    /// <summary>The property of the field a change sits at, from the type of the body down its location; none when Kiota merged a step of it (an alternative).</summary>
    private static (KiotaType Holder, KiotaMember Member)? FieldOf(KiotaCode code, ClassifiedChange change)
    {
        var address = change.Place.Operation.Address;
        var builder = code.BuilderOf(address.Path);
        var body = change.Place.Part.IsInRequest() ? builder?.BodyOf(MethodOf(address)) : builder?.AnswerOf(MethodOf(address), change.Place.Part.Part);
        var steps = change.Place.Part.Location.Skip(1).Where(step => step != Items).ToList();
        (KiotaType, KiotaMember)? field = null;
        for (var (type, rank) = (code.Type(body), 0); rank < steps.Count; rank++)
        {
            field = code.Property(type, steps[rank]);
            if (field is not (_, { } member))
            {
                return null;
            }
            type = code.Type(member.Type);
        }
        return field;
    }

    private static string MethodOf(OperationAddress address) => VerbOf(address) + "Async";

    /// <summary>The verb as Kiota writes it: <c>POST</c> is <c>Post</c>.</summary>
    private static string VerbOf(OperationAddress address) => address.Method.Length == 0 ? string.Empty : address.Method[..1].ToUpperInvariant() + address.Method[1..].ToLowerInvariant();
}
