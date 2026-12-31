namespace Foundry.Domain.Catalogue;

/// <summary>What a field holds: a scalar (<c>string</c>), or a message or an enumeration by its full name (<c>.acme.common.v1.Money</c>), and how many times.</summary>
public sealed record GrpcShape(string Type, GrpcOccurrence Occurrence);
