namespace Foundry.Domain.Design;

/// <summary>Where <c>path.naming v2</c> took the name of a path parameter, or that a person wrote it (E2.8, E2.12).</summary>
public enum NamingSource
{
    Contract,
    Dictionary,
    PreviousSegment,
    Person,
}
