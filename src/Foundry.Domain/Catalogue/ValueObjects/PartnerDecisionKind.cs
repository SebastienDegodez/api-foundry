namespace Foundry.Domain.Catalogue;

/// <summary>What the owner team of an API decides for a partner company (FR-601): to open the API to it, or to close it again.</summary>
public enum PartnerDecisionKind
{
    /// <summary>The API is opened to the company: the company's view lists it.</summary>
    Opening,

    /// <summary>The API is closed to the company again: the company's view no longer lists it.</summary>
    Closing,
}
