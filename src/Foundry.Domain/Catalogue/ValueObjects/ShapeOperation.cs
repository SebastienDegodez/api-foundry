using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>One operation of a proposed contract: its route and its fields, in the order the contract gives them.</summary>
public sealed record ShapeOperation(ShapeRoute Route, ValueList<ShapeField> Fields);
