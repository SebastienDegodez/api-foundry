using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The top-level properties of a success body the contract enumerates.</summary>
public sealed record EnumeratedFields(ValueList<EnumeratedField> Fields);
