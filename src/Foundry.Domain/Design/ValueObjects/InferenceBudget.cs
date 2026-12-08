namespace Foundry.Domain.Design;

/// <summary>
/// What one operation of a consolidation may spend (§11 Données, cost): at most <see cref="Places"/> places, each a
/// field of the document, and <see cref="Characters"/> characters of body text read; each operation has its own
/// <see cref="Allowance"/>, so that one operation never starves the next, within the allowance of the whole document
/// (<see cref="Document"/>). What goes beyond is not added, never refused, and counted in the <see cref="Omissions"/> of
/// the consolidation.
/// </summary>
internal sealed class InferenceBudget
{
    internal const int Places = 400;
    internal const long Characters = 2L * 1_048_576;

    /// <summary>
    /// The places of a whole document, all its operations together, so that it stays well under what an OpenAPI parser
    /// reads (3 Mi code points), the longest names nested the deepest included.
    /// </summary>
    internal const int DocumentPlaces = 4_000;

    private readonly Allowance operation;
    private readonly Omissions omissions;

    internal InferenceBudget(Allowance document, Omissions omissions)
    {
        operation = new Allowance(new Quota(Places, Characters), document);
        this.omissions = omissions;
    }

    /// <summary>The allowance of a whole document: its places; its body text is bounded per operation only.</summary>
    internal static Allowance Document() => new(new Quota(DocumentPlaces, long.MaxValue));

    /// <summary>Takes one place of the operation and of the document, when one is left; else the field is counted omitted.</summary>
    internal bool Place()
    {
        bool left = operation.Place();
        Omit(Omission.Field, left ? 0 : 1);
        return left;
    }

    /// <summary>Takes the characters of a body, when that many are left; else it is counted unread.</summary>
    internal bool Read(string body)
    {
        bool left = operation.Read(body);
        Omit(Omission.Body, left ? 0 : 1);
        return left;
    }

    internal void Omit(Omission omission, int count)
    {
        if (count > 0)
        {
            omissions.Add(omission, count);
        }
    }
}
