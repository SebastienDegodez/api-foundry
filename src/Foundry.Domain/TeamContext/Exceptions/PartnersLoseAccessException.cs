using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal: these APIs would have no owner any more, and partner companies would no longer read them (A4.2): the person must have read
/// the name of each before the last team is withdrawn.
/// </summary>
public sealed class PartnersLoseAccessException(IReadOnlyList<LostPartnerAccess> lost) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnersLoseAccess";

    /// <summary>Every API left without owner that a partner reads, with the companies that read it.</summary>
    public IReadOnlyList<LostPartnerAccess> Lost { get; } = lost;
}
