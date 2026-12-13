using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>One change <c>diff.classifier v1</c> found, with the operation it belongs to, as the comparison groups them (FR-301).</summary>
public sealed record ComparedChange(OperationKey Operation, OperationChange Change);
