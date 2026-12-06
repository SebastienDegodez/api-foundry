namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The inline flags of a group that change how its pattern is read (<c>(?s)</c>, <c>(?m)</c>, <c>(?d)</c>, <c>(?i)</c>,
/// <c>(?u)</c>, <c>(?x)</c>); a flag set in a group lasts to the end of that group.
/// </summary>
internal sealed class ModeScope
{
    private LineModes current;

    internal ModeScope(LineModes current)
    {
        this.current = current;
    }

    internal bool Has(LineModes mode) => (current & mode) != 0;

    /// <summary>Whether case folding is Unicode wide (<c>(?iu)</c>), the one case left to .NET.</summary>
    internal bool FoldsUnicode => Has(LineModes.IgnoreCase) && Has(LineModes.UnicodeCase);

    /// <summary>Whether case folding is ASCII only (<c>(?i)</c> without <c>u</c>), written out by the translation.</summary>
    internal bool FoldsAscii => Has(LineModes.IgnoreCase) && !Has(LineModes.UnicodeCase);

    /// <summary>The scope of a group opened here: the same flags, changed apart.</summary>
    internal ModeScope Copy() => new(current);

    internal void Apply(LineModes on, LineModes off) => current = (current | on) & ~off;
}
