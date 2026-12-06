namespace Foundry.Domain.Design;

/// <summary>
/// The calls of an operation each scope could be judged on (E2.9): all of them (<see cref="DivergencePlace.Calls"/>),
/// those of a status, those that carried a side's body as a JSON object; and what was not read.
/// </summary>
internal sealed class JudgedCalls
{
    private readonly Dictionary<string, int> scopes = [];
    private readonly UnreadCounts unread = new();

    internal void Judge(string scope) => scopes[scope] = Of(scope) + 1;

    internal int Of(string scope) => scopes.GetValueOrDefault(scope, 0);

    internal UnreadCounts Unread() => unread;
}
