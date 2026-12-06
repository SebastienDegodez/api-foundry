using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The transitions a team declares, in file order (E3.5, §14). Each belongs to the first lifecycle of its field name
/// that enumerates its <c>from</c> state, else its <c>to</c> state; one no lifecycle takes is none of theirs.
/// </summary>
public sealed record DeclaredTransitions(ValueList<DeclaredTransition> Transitions)
{
    public static DeclaredTransitions None() => new([]);

    /// <summary>Those that belong to that lifecycle, among all of them.</summary>
    internal IReadOnlyList<DeclaredTransition> Of(Lifecycle lifecycle, IReadOnlyList<Lifecycle> lifecycles) =>
        Transitions.Where(declared => lifecycle.Equals(Owner(declared, lifecycles))).ToList();

    private static Lifecycle? Owner(DeclaredTransition declared, IReadOnlyList<Lifecycle> lifecycles)
    {
        var named = lifecycles.Where(lifecycle => lifecycle.Field.Name == declared.Field).ToList();
        return named.FirstOrDefault(lifecycle => lifecycle.Field.Enumerates(declared.Transition.From))
            ?? named.FirstOrDefault(lifecycle => lifecycle.Field.Enumerates(declared.Transition.To));
    }
}
