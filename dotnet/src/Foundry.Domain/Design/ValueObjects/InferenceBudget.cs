namespace Foundry.Domain.Design;

/// <summary>
/// What one operation of a consolidation may spend (§11 Données, cost): at most <see cref="Places"/> places, each a
/// field of the document, and <see cref="Characters"/> characters of body text read; each operation has its own, so that
/// one operation never starves the next, within the places of the whole document (<see cref="DocumentBudget"/>). What
/// goes beyond is not added, never refused, and counted in the <see cref="Omissions"/> of the consolidation.
/// </summary>
internal sealed class InferenceBudget
{
    internal const int Places = 400;
    internal const long Characters = 2L * 1_048_576;

    private readonly Allowance allowance;
    private readonly DocumentBudget document;

    internal InferenceBudget(DocumentBudget document)
    {
        allowance = new Allowance(Places, Characters);
        this.document = document;
    }

    /// <summary>Takes one place of the operation and of the document, when one is left; else the field is counted omitted.</summary>
    internal bool Place()
    {
        bool left = allowance.Place() && document.Place();
        Omit(Omission.Field, left ? 0 : 1);
        return left;
    }

    /// <summary>Takes the characters of a body, when that many are left; else it is counted unread.</summary>
    internal bool Read(string body)
    {
        bool left = allowance.Read(body);
        Omit(Omission.Body, left ? 0 : 1);
        return left;
    }

    internal void Omit(Omission omission, int count) => document.Omit(omission, count);
}
