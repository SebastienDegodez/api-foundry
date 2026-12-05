using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The value a person types while editing an example, keystroke by keystroke (E5.5), as JSON text (<c>0.10</c>,
/// <c>"XL"</c>; a text that is not JSON is a string). Unlike a <see cref="CorrectedValue"/> it may be empty: the
/// person emptied the field.
/// </summary>
public sealed record EditedValue(string Text)
{
    public string Text { get; } = Text ?? "";

    public bool IsEmpty()
    {
        return PlainText.IsBlank(Text);
    }
}
