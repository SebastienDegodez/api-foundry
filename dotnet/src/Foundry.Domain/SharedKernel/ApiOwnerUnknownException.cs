namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Refusal of a change to an API whose owner Foundry cannot tell (API ownership rule, §11 Isolation): an importer of a
/// repository bound to a team may import it, but its last import failed and Microcks no longer says which APIs it
/// imports. Correcting its contract, proposing its examples or opening its pull request waits until that importer
/// imports again; reading it does not. Names the API.
/// </summary>
public sealed class ApiOwnerUnknownException(ApiIdentity api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiOwnerUnknown";

    public ApiIdentity Api { get; } = api;
}
