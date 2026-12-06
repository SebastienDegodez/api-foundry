using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What the calls of an operation gave: its node of the document, its fields.</summary>
public sealed record OperationInference(DocumentMapping Node, ValueList<InferredField> Fields);
