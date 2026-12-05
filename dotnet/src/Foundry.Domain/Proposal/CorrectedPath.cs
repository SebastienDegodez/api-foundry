using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// Where the value a person corrects sits in an item's example (<c>request.body.price</c>,
/// <c>response.body[0].name</c>), as the item traces it (E5.1).
/// </summary>
public sealed record CorrectedPath(string Text)
{
    public string Text { get; } = PlainText.IsBlank(Text)
        ? throw new ArgumentException("A correction names the path of the value it replaces", nameof(Text))
        : Text;

    internal ValueProvenance TracedIn(ItemValues traced)
    {
        return traced.Values.FirstOrDefault(Names) ?? throw new CorrectedValueNotTracedException(Text);
    }

    internal bool Names(ValueProvenance traced)
    {
        return traced.Path == Text;
    }
}
