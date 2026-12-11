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
    internal void Present(IEnumerable<DivergencePlace> fields) => read.Present().Add(fields);

    /// <summary>Each declared body field and the calls it appears in, in the order first seen.</summary>
    internal IReadOnlyList<KeyValuePair<DivergencePlace, CallCount>> Presences() => read.Present().Entries();

    internal UnreadCounts Unread() => read.Unread();
}
