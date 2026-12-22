namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: what answers at the address of the Foundry instance is no page of its catalogue (FR-501), as the sign-in page of a
/// proxy: no API is told absent, nor without owner, from such an answer.
/// </summary>
public sealed class CatalogueAnswerUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "CatalogueAnswerUnreadable";
}
