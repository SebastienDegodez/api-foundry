using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Identifies an example: its operation and its name, unique within the operation. Each technique prefixes the names of
/// its examples (<c>nominal</c>, <c>declared-error-404</c>, <c>negative-format-customer.email</c>,
/// <c>boundary.values price 0.00</c>).
/// </summary>
public sealed record ExampleKey(OperationKey Operation, ExampleName Name);
