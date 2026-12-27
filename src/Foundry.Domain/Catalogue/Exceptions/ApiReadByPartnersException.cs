using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// Refusal (A2.9): these partner companies would no longer read the API deleted, or would read the API restored again: the person must have
/// read the name of each before.
/// </summary>
public sealed class ApiReadByPartnersException(ApiDeletionChange change, IReadOnlyList<NamedPartner> partners) : Exception(ReasonOf(change))
{
    /// <summary>The reason code of a deletion refused; the entry point picks the message.</summary>
    public const string Lost = "DeletedApiReadByPartners";

    /// <summary>The reason code of a restoration refused; the entry point picks the message.</summary>
    public const string Regained = "RestoredApiReadByPartners";

    public ApiDeletionChange Change { get; } = change;

    /// <summary>Every company that reads it as long as it is not deleted, by name.</summary>
    public IReadOnlyList<NamedPartner> Partners { get; } = partners;

    private static string ReasonOf(ApiDeletionChange change) => change.Step == ApiDeletionStep.Deletion ? Lost : Regained;
}
