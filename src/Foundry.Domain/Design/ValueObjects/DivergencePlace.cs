namespace Foundry.Domain.Design;

/// <summary>
/// Where a divergence is: the part of the call, <c>request</c> or the status that answered it (<c>201</c>), and its
/// field (E2.9).
/// </summary>
public sealed record DivergencePlace(string Part, DivergenceField Field)
{
    internal const string Request = "request";
    private const string AllCalls = "";
    private const string Body = " body";

    /// <summary>
    /// The calls the field could be judged on, by name: every call for a status or a parameter, those of its status for
    /// a header, those that carried the object holding it, in the body of that part, for a body field.
    /// </summary>
    internal string Scope() => Field.Location switch
    {
        DivergenceLocation.Header => Part,
        DivergenceLocation.Body => BodyOf(Part, Field.Parent()),
        _ => AllCalls,
    };

    internal static string Calls() => AllCalls;

    /// <summary>A field of the body of that part, at that path.</summary>
    internal static DivergencePlace BodyField(string part, FieldPath path) => new(part, new DivergenceField(DivergenceLocation.Body, path));

    /// <summary>The calls whose body of that part carried the object at that path.</summary>
    internal static string BodyOf(string part, FieldPath parent) => part + Body + parent.Names;
}
