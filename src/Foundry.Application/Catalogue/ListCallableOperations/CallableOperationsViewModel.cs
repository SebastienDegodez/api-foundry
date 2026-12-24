using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The operations of the version in force of an API, by group (FR-501), each group where the contract first names it.</summary>
public sealed record CallableOperationsViewModel(ApiVersion Version, IReadOnlyList<OperationGroupViewModel> Groups);

/// <summary>A group of operations, in the order of the contract; its name is none for those the contract puts in no group.</summary>
public sealed record OperationGroupViewModel(string? Name, IReadOnlyList<CallableOperationViewModel> Operations);

/// <summary>
/// An operation and the arguments a call of it takes. Its <c>operationId</c> is none when the contract gives none:
/// <c>foundry call</c> then has no name to call it by. It is not callable either when it requires what no call sends, as a cookie.
/// One that writes is called outside the mock only when the person allows it (FR-506).
/// </summary>
public sealed record CallableOperationViewModel(OperationId? Operation, OperationKey Key, bool Callable, bool Writes, IReadOnlyList<OperationArgument> Arguments);
