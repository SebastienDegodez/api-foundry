namespace Foundry.Domain.Design;

/// <summary>
/// What a consolidation did not read or did not write, each counted in its report (cost, §11 Données): never silent.
/// </summary>
public enum Omission
{
    /// <summary>A body past the bodies read per place, or past the text of its operation.</summary>
    Body,

    /// <summary>A body that is not valid JSON, or longer than the longest read.</summary>
    Unreadable,

    /// <summary>A field past the fields of its operation.</summary>
    Field,

    /// <summary>A call whose status came after the statuses described per operation.</summary>
    Status,

    /// <summary>A property name that reads as a value (an email, an id, a key), never written.</summary>
    Name,

    /// <summary>A query parameter name that reads as a value, or past the names per operation, never written.</summary>
    QueryName,
}

/// <summary>The written form of an <see cref="Omission"/>.</summary>
public static class OmissionExtensions
{
    /// <summary>The omission as written: <c>query-name</c>.</summary>
    public static string Code(this Omission omission) => DesignCodes.Kebab(omission.ToString());
}
