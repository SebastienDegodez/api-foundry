namespace Foundry.Domain.Catalogue;

/// <summary>How many times a message gives a field.</summary>
public enum GrpcLabel
{
    /// <summary>Once; the value by default of its type stands for none.</summary>
    Singular,

    /// <summary>Once or not at all, and the message tells which (<c>optional</c>).</summary>
    Optional,

    /// <summary>Always, as a message of proto2 a proto3 file imports may ask (<c>required</c>).</summary>
    Required,

    /// <summary>Any number of times (<c>repeated</c>).</summary>
    Repeated,

    /// <summary>One value for each key (<c>map</c>).</summary>
    Map,

    /// <summary>At most one of the fields of the same choice (<c>oneof</c>).</summary>
    OneOf,
}
