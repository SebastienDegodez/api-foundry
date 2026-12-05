namespace Foundry.Domain.Contract;

/// <summary>
/// The compatibility of a proposed contract with the contract it replaces, by <c>diff.classifier v1</c> (E1.14): the
/// verdict of its worst change, or unchanged when its shape is the same; and the version number it calls to raise.
/// </summary>
public sealed class Compatibility
{
    public static readonly Compatibility Unchanged = new("unchanged", VersionBump.Patch);
    public static readonly Compatibility Compatible = new("compatible", VersionBump.Minor);
    public static readonly Compatibility Risky = new("risky", VersionBump.Minor);
    public static readonly Compatibility Breaking = new("breaking", VersionBump.Major);

    private Compatibility(string identifier, VersionBump bump)
    {
        Identifier = identifier;
        Bump = bump;
    }

    /// <summary>The compatibility as written: <c>breaking</c>.</summary>
    public string Identifier { get; }

    public VersionBump Bump { get; }

    /// <summary>The compatibility a worst verdict gives.</summary>
    public static Compatibility Of(ChangeVerdict worst) => worst switch
    {
        ChangeVerdict.Breaking => Breaking,
        ChangeVerdict.Risky => Risky,
        _ => Compatible,
    };
}
