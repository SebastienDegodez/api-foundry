using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What a measure found: the operations in both directions and the query parameters the operations do not declare
/// (E2.18).
/// </summary>
public sealed record CoverageFindings(OperationFindings Operations, ValueList<UndocumentedParameter> Parameters);
