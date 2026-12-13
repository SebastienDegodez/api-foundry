namespace Foundry.Domain.Catalogue;

/// <summary>One field of an operation of a proposed contract: where it sits and what it is (FR-107, NFR-02).</summary>
public sealed record ShapeField(FieldSpot Spot, FieldKind Kind);
