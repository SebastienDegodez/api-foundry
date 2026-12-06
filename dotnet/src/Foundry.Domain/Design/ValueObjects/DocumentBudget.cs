namespace Foundry.Domain.Design;

/// <summary>
/// What a whole consolidation may spend, all its operations together (§11 Données, cost): at most
/// <see cref="Places"/> places, each a field of the document, so that the document stays well under what an OpenAPI
/// parser reads (3 Mi code points), the longest names nested the deepest included. It counts the
/// <see cref="Omissions"/> of the consolidation.
/// </summary>
internal sealed class DocumentBudget
{
    internal const int Places = 4_000;

    private readonly Omissions omissions;
    private int places = Places;

    internal DocumentBudget(Omissions omissions)
    {
        this.omissions = omissions;
    }

    /// <summary>Takes one place of the document, when one is left.</summary>
    internal bool Place()
    {
        bool left = places > 0;
        places -= left ? 1 : 0;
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
