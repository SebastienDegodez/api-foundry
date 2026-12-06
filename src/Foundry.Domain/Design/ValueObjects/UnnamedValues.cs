namespace Foundry.Domain.Design;

/// <summary>
/// The calls of a value divergence whose value is not named (E2.9): those of a value beyond the first <see
/// cref="ValueTallyMOST_VALUES"/>, and those whose value is withheld.
/// </summary>
internal sealed class UnnamedValues
{
    private int others;
    private int withheld;

    internal void Other()
    {
        others++;
    }

    internal void Withhold()
    {
        withheld++;
    }

    internal int Others => others;

    internal int Withheld => withheld;
}
