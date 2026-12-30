using System.Globalization;
using System.Text;
using Google.Protobuf.Reflection;
using Foundry.UnitTest.GrpcMethods;

namespace Foundry.UnitTest.GrpcContexts;

/// <summary>
/// The <c>.proto</c> file of a service written from ranks, for the contracts too long to write by hand: its text, which holds the comments, and what
/// <c>protoc</c> makes of it, which holds none. A field is a <c>string</c>, or of the message or of the enumeration it names.
/// </summary>
internal sealed class BuiltProto
{
    private const string Package = "acme.payments.v1";

    private readonly FileDescriptorProto file = new() { Name = ProtoFiles.Refund, Package = Package, Syntax = "proto3", Service = { new ServiceDescriptorProto { Name = "RefundService" } } };
    private readonly StringBuilder text = new($"syntax = \"proto3\";\npackage {Package};\n");
    private readonly HashSet<string> enumerations = [];

    internal IReadOnlyList<string> Methods => [.. file.Service[0].Method.Select(method => method.Name)];

    internal string Text => text.ToString() + "service RefundService {\n" + string.Join('\n', Methods.Select(method => $"  rpc {method} (A) returns (B);")) + "\n}\n";

    internal string Descriptor => ProtoFiles.InBase64(new FileDescriptorSet { File = { file } });

    internal BuiltProto Method(string name, string sent, string received)
    {
        file.Service[0].Method.Add(new MethodDescriptorProto { Name = name, InputType = Full(sent), OutputType = Full(received) });
        return this;
    }

    /// <summary>A message of these fields, each a name and a type, none for a <c>string</c>, and what the file says of each.</summary>
    internal BuiltProto Message(string name, IEnumerable<(string Name, string? Type)> fields, string? said = null)
    {
        var message = new DescriptorProto { Name = name };
        text.Append("message ").Append(name).Append(" {\n");
        foreach (var (rank, field) in fields.Index())
        {
            text.Append(said is null ? string.Empty : $"  // {said}\n").Append(CultureInfo.InvariantCulture, $"  {field.Type ?? "string"} {field.Name} = {rank + 1};\n");
            message.Field.Add(new FieldDescriptorProto { Name = field.Name, Number = rank + 1, Label = FieldDescriptorProto.Types.Label.Optional, Type = TypeOf(field.Type), TypeName = field.Type is null ? string.Empty : Full(field.Type) });
        }

        text.Append("}\n");
        file.MessageType.Add(message);
        return this;
    }

    /// <summary>An enumeration, before the messages that name it.</summary>
    internal BuiltProto Enumeration(string name, IEnumerable<string> values)
    {
        enumerations.Add(name);
        file.EnumType.Add(new EnumDescriptorProto { Name = name, Value = { values.Select((value, number) => new EnumValueDescriptorProto { Name = value, Number = number }) } });
        return this;
    }

    private static string Full(string type) => $".{Package}.{type}";

    private FieldDescriptorProto.Types.Type TypeOf(string? type)
    {
        if (type is null)
        {
            return FieldDescriptorProto.Types.Type.String;
        }

        return enumerations.Contains(type) ? FieldDescriptorProto.Types.Type.Enum : FieldDescriptorProto.Types.Type.Message;
    }
}
