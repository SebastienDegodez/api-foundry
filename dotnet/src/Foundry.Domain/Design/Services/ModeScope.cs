namespace Foundry.Domain.Design;

/// <summary>
/// The inline flags of a group that change what <c>.</c>, <c>^</c> and <c>$</c> mean (<c>(?s)</c>, <c>(?m)</c>,
/// <c>(?d)</c>); a flag set in a group lasts to the end of that group.
/// </summary>
internal sealed class ModeScope
{
    private LineModes current;

    internal ModeScope(LineModes current)
    {
        this.current = current;
    }

    internal bool Has(LineModes mode) => (current & mode) != 0;

    /// <summary>The scope of a group opened here: the same flags, changed apart.</summary>
    internal ModeScope Copy() => new(current);

    internal void Apply(LineModes on, LineModes off) => current = (current | on) & ~off;
}
