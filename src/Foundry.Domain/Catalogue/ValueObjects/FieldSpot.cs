namespace Foundry.Domain.Catalogue;

/// <summary>Where a field of a proposed contract sits: its place (<c>request</c>, <c>response 201</c>) and its path (<c>customer.email</c>).</summary>
public sealed record FieldSpot(string Place, string Path);
