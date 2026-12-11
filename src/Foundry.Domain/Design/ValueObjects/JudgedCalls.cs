using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The calls of an operation each scope could be judged on (E2.9): all of them (<see cref="DivergencePlace.Calls"/>),
/// those of a status, those that carried a side's body as a JSON object; the calls each declared body field appears in
/// (FR-103); and what was not read.
/// </summary>
internal sealed class JudgedCalls
{
    private readonly Dictionary<string, int> scopes = [];
    private readonly ReadCalls read = new();

    internal void Judge(string scope) => scopes[scope] = Of(scope) + 1;

    internal int Of(string scope) => scopes.GetValueOrDefault(scope, 0);

    /// <summary>One more call carrying each of these declared body fields.</summary>
    internal void MarkPresent(IEnumerable<BodyFieldPlace> fields) => read.MarkPresent(fields);

    /// <summary>The counts of the declared body fields of that operation: the calls each appears in.</summary>
    internal ApiTrafficCounts FieldCounts(OperationKey operation) => read.FieldCounts(operation);

    internal UnreadCounts Unread() => read.Unread();
}
