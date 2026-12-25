namespace Foundry.Domain.Catalogue;

/// <summary>
/// A breaking change of an API as the partners it is open to read it (FR-609, FR-607): the change, and the migration guide
/// the owner team published for it; never the team, a consumer, a pull request or a count.
/// </summary>
public sealed record PartnerChange(NamedChange Change, PartnerGuide Guide);

/// <summary>A published guide as a partner reads it: the day the owner team reviewed it (UTC), and what of its text may leave the company.</summary>
public sealed record PartnerGuide(DateOnly ReviewedOn, PartnerGuideText Text);

/// <summary>
/// The explanation and the calls of a guide, each whole or not at all: none when it would name what is masked or internal,
/// since no part of it could be cut without telling that something was; no call either when no example illustrated the change.
/// </summary>
public sealed record PartnerGuideText(string? Explanation, CallPair? Code);
