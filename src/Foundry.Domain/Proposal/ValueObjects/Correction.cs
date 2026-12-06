namespace Foundry.Domain.Proposal;

/// <summary>
/// What a person writes in place of one value of a review item (E5.1): the path of the value in the example and the
/// new value.
/// </summary>
public sealed record Correction(CorrectedPath Path, CorrectedValue Value)
{
    internal const string ReviewerOrigin = "reviewer";

    public Correction(string path, string value)
        : this(new CorrectedPath(path), new CorrectedValue(value))
    {
    }

    internal ValueProvenance ApplyTo(ValueProvenance traced)
    {
        if (!Path.Names(traced))
        {
            return traced;
        }

        return new ValueProvenance(Path.Text, Value.Text, ReviewerOrigin);
    }

    internal DecisionReason ReasonFrom(ItemValues traced)
    {
        ValueProvenance previous = Path.TracedIn(traced);
        return new DecisionReason(Path.Text + ": " + previous.Value() + " → " + Value.Text);
    }

    internal ValueEdit Edit()
    {
        return new ValueEdit(Path, new EditedValue(Value.Text));
    }
}
