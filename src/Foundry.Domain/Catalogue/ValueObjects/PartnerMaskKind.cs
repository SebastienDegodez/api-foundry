namespace Foundry.Domain.Catalogue;

/// <summary>What the owner team of an API decides about a part of it (FR-602): to mask it from the partners, or to lift the mask.</summary>
public enum PartnerMaskKind
{
    /// <summary>No partner sees it any longer.</summary>
    Masking,

    /// <summary>The partners the API is opened to see it again.</summary>
    Lifting,
}
