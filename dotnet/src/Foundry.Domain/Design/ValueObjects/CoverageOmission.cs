namespace Foundry.Domain.Design;

/// <summary>What a measure did not list, each counted in its report (§11 Données): never silent.</summary>
public enum CoverageOmission
{
    /// <summary>An operation not observed past the operations listed.</summary>
    Unobserved,

    /// <summary>A call of an undocumented operation past the operations listed.</summary>
    UndocumentedCall,

    /// <summary>A use of an undocumented parameter past the parameters listed.</summary>
    Parameter,

    /// <summary>A parameter name that reads as a value, carries a credential or is too long, never listed.</summary>
    WithheldParameter,

    /// <summary>
    /// A call whose pattern reads as a value or is too long, or whose method OpenAPI does not name, never listed.
    /// </summary>
    WithheldOperation,

    /// <summary>A query name past the names read per call.</summary>
    QueryName,

    /// <summary>A call whose reading failed.</summary>
    UnreadCall,

    /// <summary>
    /// A call no contract documents on purpose: <c>OPTIONS</c>, or <c>HEAD</c> where <c>GET</c> matches the same
    /// operation; counted, never listed.
    /// </summary>
    ImplicitCall,
}

/// <summary>The written form of a <see cref="CoverageOmission"/>.</summary>
public static class CoverageOmissionExtensions
{
    /// <summary>The omission as written: <c>undocumented-call</c>.</summary>
    public static string Code(this CoverageOmission omission) => DesignCodes.Kebab(omission.ToString());
}
