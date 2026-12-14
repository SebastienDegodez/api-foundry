using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Read model of <see cref="IDesignOperationTraffic"/> (FR-103, NFR-02, EP-001-S11): for one API counted, the calls of each
/// of its operations counted. Names and numbers only, never a value.
/// </summary>
public sealed record PublishedApiOperationCalls(ApiIdentity Api, IReadOnlyList<PublishedOperationCallCount> Operations);

/// <summary>An operation (<c>POST /refunds</c>), its calls, and the calls each field of the body of its request appears in.</summary>
public sealed record PublishedOperationCallCount(string Operation, int Calls, IReadOnlyList<PublishedFieldCallCount> Fields);

/// <summary>A field of the body of a request, its path written <c>parent.child</c>, and the calls it appears in.</summary>
public sealed record PublishedFieldCallCount(string Field, int Calls);
