using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// Where a field sits in a part of a call: its location (<c>body</c>, <c>query</c>, <c>path</c>, <c>header</c>,
/// <c>status</c>) and its names, from the body's root down to it (<c>customer</c>, <c>email</c>) or the one name of a
/// parameter or header (E2.9).
/// </summary>
public sealed record FieldTrail(string Location, ValueList<string> Names)
{
    /// <summary>The names written with <c>.</c> between them.</summary>
    public string Text() => string.Join('.', Names);
}
