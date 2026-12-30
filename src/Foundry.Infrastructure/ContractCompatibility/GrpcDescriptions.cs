using System.Globalization;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.OpenApi;
using Google.Protobuf;
using Google.Protobuf.Collections;
using Google.Protobuf.Reflection;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// Reads the contract of a gRPC service (anti-corruption layer): the descriptor <c>protoc</c> made of its files, with Google.Protobuf, which
/// refuses messages nested too deep, and the comments of these files (<see cref="ProtoComments"/>), which the descriptor leaves out. A
/// contract too long, of too many types or whose names no page could show is refused.
/// </summary>
internal sealed class GrpcDescriptions : IGrpcDescriptions
{
    /// <summary>The characters of a descriptor in base 64, 1 MiB once read: a message without any field takes there two bytes, and 400 in memory.</summary>
    private const int LongestDescriptor = 1_398_104;

    /// <summary>The files a contract imports at most, those of its imports included: what a page could list.</summary>
    private const int MostImports = 1_000;

    private const string Google = "google/protobuf/";

    public ContractGrpc Service(GrpcContractSource source)
    {
        if (source.Texts.Sum(text => (long)text.Length) > ReadingLimits.Characters)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        var files = Files(source.Descriptor);
        var (file, service) = files.SelectMany(file => file.Service.Select(service => (file, service)))
            .FirstOrDefault(held => GrpcDeclaredTypes.Under("." + held.file.Package, held.service.Name) == "." + source.Service);
        if (service is null || file.Syntax != "proto3")
        {
            throw new ContractNotReadableException();
        }

        return Described(files, file, service, ProtoComments.Of(source.Texts));
    }

    /// <summary>The files of a descriptor in base 64; <see cref="ContractNotReadableException"/> for one too long or that is none.</summary>
    internal static RepeatedField<FileDescriptorProto> Files(string descriptor)
    {
        if (descriptor.Length > LongestDescriptor)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        try
        {
            return FileDescriptorSet.Parser.ParseFrom(Convert.FromBase64String(descriptor)).File;
        }
        catch (Exception unreadable) when (unreadable is InvalidProtocolBufferException or FormatException)
        {
            throw new ContractNotReadableException(unreadable);
        }
    }

    private static ContractGrpc Described(IReadOnlyList<FileDescriptorProto> files, FileDescriptorProto file, ServiceDescriptorProto service, ProtoComments comments)
    {
        var holder = GrpcDeclaredTypes.Under("." + file.Package, service.Name)[1..];
        var walk = new GrpcTypeWalk(GrpcDeclaredTypes.Of(files), comments);
        List<DescribedGrpcMethod> methods = [.. service.Method.Select(method => new DescribedGrpcMethod(
            GrpcDeclaredTypes.Checked(method.Name), new(GrpcDeclaredTypes.Checked(method.InputType), method.ClientStreaming), new(GrpcDeclaredTypes.Checked(method.OutputType), method.ServerStreaming))
        {
            Words = new(comments.Of(holder, method.Name), method.Options?.Deprecated is true),
        })];
        walk.From(methods.SelectMany(method => new[] { method.Sent.Type, method.Received.Type }));
        var held = files.Select(known => known.Name).ToHashSet(StringComparer.Ordinal);
        return new ContractGrpc(methods, walk.Messages, walk.Enumerations)
        {
            Words = new(comments.Of(file.Package, service.Name), service.Options?.Deprecated is true),
            Imports = ImportedBy(file, files),
            MissingFiles = [.. Declared(files.SelectMany(known => known.Dependency)).Where(name => !held.Contains(name)).Distinct(StringComparer.Ordinal)],
        };
    }

    /// <summary>The files this one imports, then those they import in turn, each once: files may import one another.</summary>
    private static List<string> ImportedBy(FileDescriptorProto file, IEnumerable<FileDescriptorProto> files)
    {
        var held = files.ToLookup(known => known.Name, StringComparer.Ordinal);
        var named = new HashSet<string>(StringComparer.Ordinal) { file.Name };
        var imported = new List<string>();
        var reading = new Queue<FileDescriptorProto>([file]);
        while (reading.TryDequeue(out var read))
        {
            foreach (var name in Declared(read.Dependency).Where(named.Add))
            {
                imported.Add(imported.Count < MostImports ? name : throw new ContractNotReadableException(ContractNotReadableReason.TooLarge));
                foreach (var known in held[name])
                {
                    reading.Enqueue(known);
                }
            }
        }

        return imported;
    }

    /// <summary>The files imported that are not those of Google, which every client has.</summary>
    private static IEnumerable<string> Declared(IEnumerable<string> imported) => imported.Where(name => !name.StartsWith(Google, StringComparison.Ordinal)).Select(GrpcDeclaredTypes.Checked);
}

/// <summary>The messages and the enumerations the files of a contract declare, by their full name after a dot (<c>.acme.common.v1.Money</c>).</summary>
internal sealed class GrpcDeclaredTypes
{
    /// <summary>The types a contract declares at most.</summary>
    private const int Most = 20_000;

    /// <summary>The characters of a full name at most: what a page could show.</summary>
    private const int LongestName = 500;

    private readonly Dictionary<string, (DescriptorProto Message, bool Proto2)> messages = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EnumDescriptorProto> enumerations = new(StringComparer.Ordinal);

    internal static GrpcDeclaredTypes Of(IReadOnlyList<FileDescriptorProto> files)
    {
        var declared = new GrpcDeclaredTypes();
        foreach (var file in files)
        {
            declared.Add("." + file.Package, file.MessageType, file.EnumType, proto2: file.Syntax != "proto3");
        }

        return declared;
    }

    /// <summary>Whether a page could show this full name.</summary>
    internal static bool IsNameable(string name) => name.Length <= LongestName;

    internal static string Checked(string name) => IsNameable(name) ? name : throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);

    /// <summary>The full name of a type within this package or this message.</summary>
    internal static string Under(string holder, string name) => Checked(holder.Length <= 1 ? "." + name : holder + "." + name);

    internal (DescriptorProto Message, bool Proto2)? Message(string name) => messages.TryGetValue(name, out var message) ? message : null;

    internal EnumDescriptorProto? Enumeration(string name) => enumerations.GetValueOrDefault(name);

    /// <summary>One level of messages at a time: the parser refused those nested beyond its own limit.</summary>
    private void Add(string holder, IEnumerable<DescriptorProto> declared, IEnumerable<EnumDescriptorProto> values, bool proto2)
    {
        foreach (var enumeration in values)
        {
            enumerations.TryAdd(Under(holder, enumeration.Name), enumeration);
        }

        foreach (var message in declared)
        {
            var name = Under(holder, message.Name);
            messages.TryAdd(name, (message, proto2));
            Add(name, message.NestedType, message.EnumType, proto2);
        }

        if (messages.Count + enumerations.Count > Most)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }
    }
}

/// <summary>The types the methods of a service lead to, each described once, in the order they are met.</summary>
internal sealed class GrpcTypeWalk(GrpcDeclaredTypes declared, ProtoComments comments)
{
    /// <summary>The number after the last one a field may have.</summary>
    private const int AfterLast = 536_870_912;

    private readonly HashSet<string> seen = new(StringComparer.Ordinal);

    internal List<DescribedGrpcMessage> Messages { get; } = [];

    internal List<DescribedGrpcEnumeration> Enumerations { get; } = [];

    internal void From(IEnumerable<string> types)
    {
        var waiting = new Queue<string>(types);
        while (waiting.TryDequeue(out var type))
        {
            if (!seen.Add(type))
            {
                continue;
            }

            if (declared.Message(type) is { } found)
            {
                var message = Described(type, found.Message, found.Proto2);
                Messages.Add(message);
                message.Fields.Where(field => field.Type.StartsWith('.')).ToList().ForEach(field => waiting.Enqueue(field.Type));
            }
            else if (declared.Enumeration(type) is { } enumeration)
            {
                Enumerations.Add(Described(type, enumeration));
            }
        }
    }

    private DescribedGrpcMessage Described(string name, DescriptorProto message, bool proto2) => new(
        name, [.. message.Field.Select(field => Described(name, message, field, proto2))], [.. message.ReservedRange.Select(Written), .. message.ReservedName.Select(GrpcDeclaredTypes.Checked)])
    {
        Words = Words(name, message.Options?.Deprecated is true),
    };

    private DescribedGrpcEnumeration Described(string name, EnumDescriptorProto enumeration) =>
        new(name, [.. enumeration.Value.Select(value => new DescribedGrpcValue(GrpcDeclaredTypes.Checked(value.Name), value.Number)
        {
            Words = new(comments.Of(name[1..], value.Name), value.Options?.Deprecated is true),
        })])
        {
            Words = Words(name, enumeration.Options?.Deprecated is true),
        };

    /// <summary>What the files say of the type of this full name, read under what holds it.</summary>
    private DescribedGrpcWords Words(string type, bool deprecated)
    {
        var cut = type.LastIndexOf('.');
        return new(comments.Of(type[Math.Min(1, cut)..cut], type[(cut + 1)..]), deprecated);
    }

    private DescribedGrpcField Described(string holder, DescriptorProto message, FieldDescriptorProto field, bool proto2)
    {
        var words = new DescribedGrpcWords(comments.Of(holder[1..], field.Name), field.Options?.Deprecated is true);
        var name = GrpcDeclaredTypes.Checked(field.Name);
        if (Entry(message, field) is { } entry)
        {
            return new DescribedGrpcField(name, field.Number, TypeOf(entry.Value), DescribedGrpcLabel.Map) { Of = TypeOf(entry.Key), Words = words };
        }

        var label = Label(message, field, proto2);
        return new DescribedGrpcField(name, field.Number, TypeOf(field), label)
        {
            Of = label == DescribedGrpcLabel.OneOf ? GrpcDeclaredTypes.Checked(message.OneofDecl[field.OneofIndex].Name) : null,
            Words = words,
        };
    }

    /// <summary>The key and the value of a map, which <c>protoc</c> writes as a message of its own, repeated; none for another field.</summary>
    private (FieldDescriptorProto Key, FieldDescriptorProto Value)? Entry(DescriptorProto message, FieldDescriptorProto field) =>
        field.Type == FieldDescriptorProto.Types.Type.Message && message.NestedType.Count > 0
        && declared.Message(field.TypeName)?.Message is { Options.MapEntry: true, Field: { Count: 2 } entry } ? (entry[0], entry[1]) : null;

    private static DescribedGrpcLabel Label(DescriptorProto message, FieldDescriptorProto field, bool proto2) => field switch
    {
        { Proto3Optional: true } => DescribedGrpcLabel.Optional,
        { HasOneofIndex: true, OneofIndex: var choice } when choice >= 0 && choice < message.OneofDecl.Count => DescribedGrpcLabel.OneOf,
        { Label: FieldDescriptorProto.Types.Label.Repeated } => DescribedGrpcLabel.Repeated,
        { Label: FieldDescriptorProto.Types.Label.Required } => DescribedGrpcLabel.Required,
        _ => proto2 ? DescribedGrpcLabel.Optional : DescribedGrpcLabel.Singular,
    };

    /// <summary>The scalar as a file writes it (<c>sfixed64</c>), or the full name of a message or of an enumeration.</summary>
    private static string TypeOf(FieldDescriptorProto field) => GrpcDeclaredTypes.Checked(
        field.TypeName.Length == 0 ? field.Type.ToString().ToLowerInvariant() : "." + field.TypeName.TrimStart('.'));

    /// <summary>The numbers reserved as a file writes them, the descriptor giving the number after the last.</summary>
    private static string Written(DescriptorProto.Types.ReservedRange range)
    {
        var first = range.Start.ToString(CultureInfo.InvariantCulture);
        return range.End switch
        {
            >= AfterLast => first + " to max",
            var end when end == range.Start + 1 => first,
            var end => first + " to " + (end - 1).ToString(CultureInfo.InvariantCulture),
        };
    }
}
