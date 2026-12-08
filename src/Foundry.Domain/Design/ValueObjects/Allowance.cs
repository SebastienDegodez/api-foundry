namespace Foundry.Domain.Design;

/// <summary>
/// What may still be spent (§11 Données, cost): a <see cref="Quota"/> left, drawn from a wider allowance when there is
/// one, so that a spending is taken from both or from neither. One operation has its own, within the one of the whole
/// document (<see cref="InferenceBudget"/>).
/// </summary>
internal sealed class Allowance
{
    private readonly Allowance? within;
    private Quota left;

    internal Allowance(Quota left, Allowance? within = null)
    {
        this.left = left;
        this.within = within;
    }

    /// <summary>Takes one place, when one is left.</summary>
    internal bool Place() => Spend(new Quota(1, 0));

    /// <summary>Takes the characters of a body, when that many are left.</summary>
    internal bool Read(string body) => Spend(new Quota(0, body.Length));

    private bool Spend(Quota cost)
    {
        bool spent = left.Covers(cost) && (within?.Spend(cost) ?? true);
        left = spent ? left.Less(cost) : left;
        return spent;
    }
}
