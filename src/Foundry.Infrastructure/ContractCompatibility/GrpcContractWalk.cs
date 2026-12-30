using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// One reading of the shape of a gRPC service: each of its methods, then each message and each enumeration they use, once, as what the
/// client sends, receives, or both; never unrolled in each method, so that messages that hold one another
/// are read in time proportional to their text. A type is named as a file of the package of the service writes it, so that a package of the
/// next version names it alike. One no file declares is a fact of its own; one no method uses is not read.
/// </summary>
internal sealed class GrpcContractWalk(string package, GrpcFileTypes types, ShapeSheet facts)
{
    private const string Google = "google.protobuf.";

    private readonly HashSet<string> received = new(StringComparer.Ordinal);
    private readonly HashSet<string> sent = new(StringComparer.Ordinal);
    private readonly Queue<string> next = new();

    internal IReadOnlyList<ShapeFact> Facts(ProtoService service)
    {
        Follow(service.Methods.Select(method => method.Received.Type), received);
        Follow(service.Methods.Select(method => method.Sent.Type), sent);
        foreach (var method in service.Methods)
        {
            Method(method);
        }

        foreach (var type in received.Union(sent, StringComparer.Ordinal))
        {
            Type(type);
        }

        return facts.Facts;
    }

    /// <summary>Meets the types these names lead to, however far.</summary>
    private void Follow(IEnumerable<string> names, HashSet<string> met)
    {
        foreach (var name in names)
        {
            Meet(package, name, met);
        }

        while (next.TryDequeue(out var type))
        {
            foreach (var field in types.Message(type)?.Fields ?? [])
            {
                Meet(type, field.Type, met);
            }
        }
    }

    private void Meet(string scope, string name, HashSet<string> met)
    {
        if (!GrpcFileTypes.IsScalar(name) && Known(scope, name) is var type && !type.StartsWith(Google, StringComparison.Ordinal) && met.Add(type))
        {
            next.Enqueue(type);
        }
    }

    /// <summary>The full name of the type a name stands for within this message or this package; the name itself when no file declares it.</summary>
    private string Known(string scope, string name) => types.Resolved(scope, name, facts.Step) ?? name.TrimStart('.');

    private void Method(ProtoMethod method)
    {
        var place = FactPlace.OfMethod(method.Name);
        facts.Add(place, FacetKind.Operation);
        Deprecation(place, method.Deprecated);
        Exchange(place.Asked(), method.Sent);
        Exchange(place.Answered(), method.Received);
    }

    private void Exchange(FactPlace place, ProtoExchange exchange)
    {
        facts.Add(new ShapeFact(place, new Facet(FacetKind.Exchanges, Use(place, package, exchange.Type))));
        if (exchange.Stream)
        {
            facts.Add(place, FacetKind.Stream);
        }
    }

    /// <summary>Tells that what is at this place uses this type; gives its name, as a file of the package of the service writes it.</summary>
    private string Use(FactPlace place, string scope, string name)
    {
        if (GrpcFileTypes.IsScalar(name))
        {
            return name;
        }

        var type = Known(scope, name);
        var shown = Shown(type);
        if (!type.StartsWith(Google, StringComparison.Ordinal))
        {
            facts.Add(new ShapeFact(place, new Facet(FacetKind.Named, shown)));
        }

        return shown;
    }

    private string Shown(string type) => package.Length > 0 && type.StartsWith(package + ".", StringComparison.Ordinal) ? type[(package.Length + 1)..] : type;

    private void Type(string name)
    {
        if (types.Enumeration(name) is { } enumeration)
        {
            Values(Sided(FactPlace.OfEnumeration(Shown(name)), name), enumeration);
            return;
        }

        var place = Sided(FactPlace.OfMessage(Shown(name)), name);
        if (types.Message(name) is not { } message)
        {
            facts.Add(place, FacetKind.Undeclared);
            return;
        }

        Remarks(place, message.Remarks);
        foreach (var field in message.Fields)
        {
            Field(place.Then(field.Name), name, field);
        }
    }

    private FactPlace Sided(FactPlace type, string name)
    {
        if (!received.Contains(name))
        {
            return type.Asked();
        }

        return sent.Contains(name) ? type.AskedAndAnswered() : type.Answered();
    }

    private void Remarks(FactPlace place, ProtoRemarks remarks)
    {
        facts.Add(place, FacetKind.Described);
        Deprecation(place, remarks.Deprecated);
        foreach (var numbers in ReservedNumbers.Of(remarks.Reserved).Written())
        {
            facts.Add(new ShapeFact(place, new Facet(FacetKind.Reserved, numbers)));
        }
    }

    private void Values(FactPlace place, ProtoEnumeration enumeration)
    {
        Remarks(place, enumeration.Remarks);
        foreach (var value in enumeration.Values)
        {
            facts.Add(new ShapeFact(place.Numbered(value.Name), new Facet(FacetKind.EnumValue, value.Name)));
            Number(place.Numbered(value.Name), value.Number);
            Deprecation(place.Numbered(value.Name), value.Deprecated);
        }
    }

    private void Field(FactPlace place, string message, ProtoField field)
    {
        facts.Add(place, FacetKind.Field);
        Number(place, field.Number);
        var type = Use(place, message, field.Type);
        var ofNumbers = types.Enumeration(Known(message, field.Type)) is not null;
        facts.Add(new ShapeFact(place, new Facet(FacetKind.Typing, Written(field, type))));
        if (ofNumbers)
        {
            facts.Add(place, FacetKind.OfNumbers);
        }

        if (field.Choice is { } choice)
        {
            facts.Add(new ShapeFact(place, new Facet(FacetKind.Grouping, choice)));
        }

        if (field.Label is ProtoLabel.Required)
        {
            facts.Add(place, FacetKind.Required);
        }

        // A message always tells whether it was left out, « optional » or not.
        if (field.Label is ProtoLabel.Optional && (ofNumbers || GrpcFileTypes.IsScalar(field.Type)))
        {
            facts.Add(place, FacetKind.Explicit);
        }

        Deprecation(place, field.Deprecated);
    }

    private static string Written(ProtoField field, string type)
    {
        if (field.Keys is { } keys)
        {
            return $"map<{keys}, {type}>";
        }

        return field.Label is ProtoLabel.Repeated ? "repeated " + type : type;
    }

    private void Number(FactPlace place, long number) => facts.Add(new ShapeFact(place, new Facet(FacetKind.Number, number.ToString(System.Globalization.CultureInfo.InvariantCulture))));

    private void Deprecation(FactPlace place, bool deprecated)
    {
        if (deprecated)
        {
            facts.Add(place, FacetKind.Obsolete);
        }
    }
}

/// <summary>The messages and the enumerations the files of a contract declare, by their full name (<c>acme.common.v1.Money</c>); the first declaration of a name is kept.</summary>
internal sealed class GrpcFileTypes
{
    /// <summary>The types a contract declares at most.</summary>
    private const int Most = 20_000;

    private static readonly HashSet<string> Scalars =
        ["double", "float", "int32", "int64", "uint32", "uint64", "sint32", "sint64", "fixed32", "fixed64", "sfixed32", "sfixed64", "bool", "string", "bytes"];

    private readonly Dictionary<string, ProtoMessage> messages = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ProtoEnumeration> enumerations = new(StringComparer.Ordinal);

    internal static GrpcFileTypes Of(IEnumerable<ProtoFile> files)
    {
        var types = new GrpcFileTypes();
        foreach (var file in files)
        {
            types.Add(file.Package, file.Messages, file.Enumerations);
        }

        return types;
    }

    internal static bool IsScalar(string name) => Scalars.Contains(name);

    internal ProtoMessage? Message(string name) => messages.GetValueOrDefault(name);

    internal ProtoEnumeration? Enumeration(string name) => enumerations.GetValueOrDefault(name);

    /// <summary>
    /// The full name of the type this one stands for within this message or this package: the closest one, from the innermost scope to the
    /// outermost one, as <c>protoc</c> looks for it; none when no file declares it. Each scope looked in is counted.
    /// </summary>
    internal string? Resolved(string scope, string name, Action<int> count)
    {
        if (name.StartsWith('.'))
        {
            return IsDeclared(name[1..]) ? name[1..] : null;
        }

        for (var within = scope; within.Length > 0; within = within[..Math.Max(within.LastIndexOf('.'), 0)])
        {
            count(1);
            if (IsDeclared(within + "." + name))
            {
                return within + "." + name;
            }
        }

        return IsDeclared(name) ? name : null;
    }

    private bool IsDeclared(string name) => messages.ContainsKey(name) || enumerations.ContainsKey(name);

    /// <summary>One level of messages at a time: the reader refused those nested too deep.</summary>
    private void Add(string holder, IEnumerable<ProtoMessage> declared, IEnumerable<ProtoEnumeration> values)
    {
        foreach (var enumeration in values)
        {
            enumerations.TryAdd(Full(holder, enumeration.Name), enumeration);
        }

        foreach (var message in declared)
        {
            var name = Full(holder, message.Name);
            messages.TryAdd(name, message);
            Add(name, message.Messages, message.Enumerations);
        }
    }

    private string Full(string holder, string name) =>
        messages.Count + enumerations.Count < Most ? GrpcDeclaredTypes.Checked(holder.Length == 0 ? name : holder + "." + name) : throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
}
