namespace Foundry.Domain.Catalogue;

/// <summary>What the owner team of an API decides for a partner company (FR-601): to open the API to it, to close it again, or to leave closed what an import proposed.</summary>
public enum PartnerDecisionKind
{
    /// <summary>The API is opened to the company: the company's view lists it.</summary>
    Opening,

    /// <summary>The API is closed to the company again: the company's view no longer lists it.</summary>
    Closing,

    /// <summary>The opening an import proposed is dismissed: the API stays closed to the company, and nothing is to be confirmed any more.</summary>
    Dismissal,
}
