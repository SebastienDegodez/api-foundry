namespace Foundry.Domain.Design;

/// <summary>
/// What an object schema says of the members it does not declare, as its <c>additionalProperties</c> says it: nothing,
/// that it admits them (<c>true</c> or a schema), or that it forbids them (<c>false</c>).
/// </summary>
public sealed record AdditionalProperties
{
    private readonly Admission admission;

    private AdditionalProperties(Admission admission) => this.admission = admission;

    private enum Admission
    {
        Unspecified,
        Admitted,
        Forbidden,
    }

    /// <summary>A schema that does not write <c>additionalProperties</c>.</summary>
    public static AdditionalProperties Unspecified() => new(Admission.Unspecified);

    /// <summary><c>additionalProperties: true</c> or a schema: any other member is admitted.</summary>
    public static AdditionalProperties Admitted() => new(Admission.Admitted);

    /// <summary><c>additionalProperties: false</c>: no member beyond the declared ones.</summary>
    public static AdditionalProperties Forbidden() => new(Admission.Forbidden);

    /// <summary>
    /// Whether a member the object does not declare diverges from it: always when the contract forbids it, never when it
    /// admits it, and when it says nothing, as soon as the object declares a property (an object without one is free).
    /// </summary>
    internal bool Closes(bool declaresProperties) =>
        admission == Admission.Forbidden || (admission == Admission.Unspecified && declaresProperties);
}
