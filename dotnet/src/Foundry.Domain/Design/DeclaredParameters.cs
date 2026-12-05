using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The parameters an operation declares, its path item's included.</summary>
public sealed record DeclaredParameters(ValueList<DeclaredParameter> Parameters);
