namespace Foundry.Application.TeamSpace;

/// <summary>
/// Refusal: the catalogue holds no API of this name to assign (A4.1): none with a contract, or one private to a team the person is not
/// in, which they are never told of.
/// </summary>
public sealed class AssignedApiUnknownException(string api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AssignedApiUnknown";

    public string Api { get; } = api;
}
