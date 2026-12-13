using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of <see cref="CountOperationTrafficUseCase"/> (FR-103, NFR-02, EP-001-S11): for one API counted, the calls of
/// each of its operations counted. Names and numbers only, never a value.
/// </summary>
public sealed record ApiOperationCalls(ApiIdentity Api, IReadOnlyList<OperationCallCount> Operations);

/// <summary>An operation (<c>POST /refunds</c>), its calls, and the calls each field of the body of its request appears in.</summary>
public sealed record OperationCallCount(string Operation, int Calls, IReadOnlyList<FieldCallCount> Fields);

/// <summary>A field of the body of a request, its path written <c>parent.child</c>, and the calls it appears in.</summary>
public sealed record FieldCallCount(string Field, int Calls);
