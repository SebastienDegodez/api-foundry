namespace Foundry.Application.Catalogue;

/// <summary>
/// Failure: the answer of the recette to a write did not come whole, or not in time, or the person stopped the command before it (FR-506): the write may have been done. It is never sent
/// again, and the person is told to look before they do. It keeps no cause, as <see cref="RecetteUnreachableException"/>.
/// </summary>
public sealed class RecetteWriteUnconfirmedException(RecetteFailure failure) : Exception(Reason)
{
    /// <summary>The reason code of the failure; the entry point picks the message.</summary>
    public const string Reason = "RecetteWriteUnconfirmed";

    public RecetteFailure Failure { get; } = failure;
}
