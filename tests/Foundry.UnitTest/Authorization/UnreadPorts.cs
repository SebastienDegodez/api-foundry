using System.Reflection;

namespace Foundry.UnitTest.Authorization;

/// <summary>A port of <see cref="UnreadPorts"/> was called: the use case let the user through.</summary>
public sealed class PortCalledException(string member) : Exception($"{member} was called.");

/// <summary>
/// The ports of a use case that refuses the user first: each remembers that it was called, so that a scenario can tell
/// that nothing of the team space was read before the refusal.
/// </summary>
public sealed class UnreadPorts
{
    private readonly List<string> calls = [];

    /// <summary>The members of the ports called so far.</summary>
    public IReadOnlyList<string> Calls => calls;

    public T Of<T>()
        where T : class
    {
        var port = DispatchProxy.Create<T, UnreadPort>();
        ((UnreadPort)(object)port).Calls = calls;
        return port;
    }

    /// <summary>One port: every call is noted, then fails.</summary>
    public class UnreadPort : DispatchProxy
    {
        internal List<string> Calls { get; set; } = [];

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            var member = $"{targetMethod?.DeclaringType?.Name}.{targetMethod?.Name}";
            Calls.Add(member);
            throw new PortCalledException(member);
        }
    }
}
