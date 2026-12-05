namespace Foundry.Domain.Proposal;

/// <summary>
/// What a person types in place of one value of an item's example while editing it (E5.5): the path of the value and
/// the value typed so far.
/// </summary>
public sealed record ValueEdit(CorrectedPath Path, EditedValue Value)
{
    public ValueEdit(string path, string value)
        : this(new CorrectedPath(path), new EditedValue(value))
    {
    }
}
