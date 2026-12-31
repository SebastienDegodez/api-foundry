namespace Foundry.Domain.Catalogue;

/// <summary>The messages and the enumerations of a gRPC contract by their full name, first-class collection.</summary>
public sealed class GrpcTypes
{
    private readonly Dictionary<string, GrpcMessage> messages;
    private readonly Dictionary<string, GrpcEnumeration> enumerations;

    public GrpcTypes(IEnumerable<GrpcMessage> messages, IEnumerable<GrpcEnumeration> enumerations)
    {
        this.messages = messages.DistinctBy(message => message.Name(), StringComparer.Ordinal).ToDictionary(message => message.Name(), StringComparer.Ordinal);
        this.enumerations = enumerations.DistinctBy(values => values.Name(), StringComparer.Ordinal).ToDictionary(values => values.Name(), StringComparer.Ordinal);
    }

    /// <summary>The message of that full name; none when the contract describes none, and for a type Google gives, known by its name.</summary>
    public GrpcMessage? Message(string type) => GrpcWellKnown.Is(type) ? null : messages.GetValueOrDefault(type);

    public GrpcEnumeration? Enumeration(string type) => enumerations.GetValueOrDefault(type);

    /// <summary>Whether a field of this type can be read: a type of a file Microcks does not hold cannot.</summary>
    public bool Knows(string type) => GrpcScalar.Is(type) || GrpcWellKnown.Is(type) || messages.ContainsKey(type) || enumerations.ContainsKey(type);
}
