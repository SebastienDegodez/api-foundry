namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>One <c>.proto</c> file as its text declares it: nothing is resolved, a type is named as the file writes it.</summary>
internal sealed record ProtoFile(string Package, IReadOnlyList<ProtoMessage> Messages, IReadOnlyList<ProtoEnumeration> Enumerations, IReadOnlyList<ProtoService> Services);

/// <summary>A service and its methods.</summary>
internal sealed record ProtoService(string Name, IReadOnlyList<ProtoMethod> Methods);

/// <summary>A method: the message it takes and the one it gives, each as a stream or not.</summary>
internal sealed record ProtoMethod(string Name, ProtoExchange Sent, ProtoExchange Received, bool Deprecated);

/// <summary>What a method takes or gives.</summary>
internal sealed record ProtoExchange(string Type, bool Stream);

/// <summary>A message, with those it holds.</summary>
internal sealed record ProtoMessage(string Name, IReadOnlyList<ProtoField> Fields, ProtoRemarks Remarks, IReadOnlyList<ProtoMessage> Messages, IReadOnlyList<ProtoEnumeration> Enumerations);

/// <summary>What a message or an enumeration says of itself: the numbers it reserves, and whether it is deprecated.</summary>
internal sealed record ProtoRemarks(IReadOnlyList<string> Reserved, bool Deprecated);

/// <summary>How a field holds its values.</summary>
internal enum ProtoLabel
{
    /// <summary>One value, which proto3 does not tell from none.</summary>
    Single,

    /// <summary>One value, told from none.</summary>
    Optional,
    Required,
    Repeated,
}

/// <summary>A field of a message: its type, that of its keys when it is a <c>map</c>, and the exclusive choice it is in.</summary>
internal sealed record ProtoField(string Name, long Number, string Type, ProtoLabel Label)
{
    internal string? Keys { get; init; }

    internal string? Choice { get; init; }

    internal bool Deprecated { get; init; }

    /// <summary>Its name in JSON: the one the file gives, else its name without the underscores, a capital after each.</summary>
    internal string JsonName => GivenJsonName ?? InJson(Name);

    internal string? GivenJsonName { get; init; }

    internal static string InJson(string name) =>
        string.Concat(name.Select((letter, at) => at > 0 && name[at - 1] == '_' ? char.ToUpperInvariant(letter) : letter).Where(letter => letter != '_'));
}

/// <summary>An enumeration.</summary>
internal sealed record ProtoEnumeration(string Name, IReadOnlyList<ProtoValue> Values, ProtoRemarks Remarks);

/// <summary>A value of an enumeration.</summary>
internal sealed record ProtoValue(string Name, long Number, bool Deprecated);
