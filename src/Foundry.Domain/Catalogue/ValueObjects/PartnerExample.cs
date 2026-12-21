namespace Foundry.Domain.Catalogue;

/// <summary>
/// A verified example as the view of a partner company keeps it (FR-104, FR-607, principle 7): which example of which
/// operation, and what vouches for it to a partner, its technique and the day the owner team last reviewed it; never who
/// reviewed it, nor the origin of its values, nor its values.
/// </summary>
public sealed record PartnerExample(ExampleOfOperation Example, PartnerExampleTrace Trace)
{
    /// <summary>
    /// This delivered example as a partner reads it: its answer and the instant of its last review, attributed to the owner
    /// team; the reviewer's name and the kinds of origin of its values stay inside.
    /// </summary>
    public static PartnerExample Of(DeliveredApiExample delivered) =>
        new(delivered.Example, new PartnerExampleTrace(delivered.Trace.Making.Answer, delivered.Trace.Endorsement.Reviewer?.At));
}

/// <summary>What an example answers (its technique, the status of its response), and when the owner team last reviewed it; undated for a review kept before its instant was.</summary>
public sealed record PartnerExampleTrace(ExampleAnswer Answer, DateTimeOffset? ReviewedAt);
