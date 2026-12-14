using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The calls counted of one API in the window (FR-103, EP-001-S11), operation by operation. Names and numbers only.</summary>
public sealed record ObservedApiTraffic(ApiIdentity Api, IReadOnlyList<ObservedOperationTraffic> Operations);

/// <summary>
/// An operation by its key (<c>POST /refunds</c>), its calls, the calls each field of the body of its request appears in,
/// and the calls each named service made of it (FR-303).
/// </summary>
public sealed record ObservedOperationTraffic(string Key, int Calls, IReadOnlyList<ObservedFieldTraffic> Fields)
{
    /// <summary>The calls each service named the caller made of the operation (FR-303); a call that named none is in none.</summary>
    public IReadOnlyList<ObservedCallerTraffic> Callers { get; init; } = [];
}

/// <summary>A field of the body of a request, its path written <c>parent.child</c>, and the calls it appears in.</summary>
public sealed record ObservedFieldTraffic(string Field, int Calls);

/// <summary>A service named the caller of an operation, and the calls it made of it (FR-303).</summary>
public sealed record ObservedCallerTraffic(string Caller, int Calls);
