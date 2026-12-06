using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The operations of a contract no call matched, in contract order, and the operations the calls used that it does not
/// document, in the order their first call arrived (E2.18).
/// </summary>
public sealed record OperationFindings(ValueList<OperationKey> Unobserved, ValueList<UndocumentedOperation> Undocumented);
