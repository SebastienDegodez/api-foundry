namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Whether a generation writes required-only or complete examples (E1.16). Shared kernel: Team context reads it from
/// the team configuration (key <c>examples</c>), Test design applies it.
/// </summary>
public sealed class ExamplesMode
{
    private ExamplesMode(string text)
    {
        Text = text;
    }

    public static ExamplesMode RequiredOnly { get; } = new("required-only");

    public static ExamplesMode Complete { get; } = new("complete");

    /// <summary>The mode as the configuration writes it.</summary>
    public string Text { get; }

    /// <summary>
    /// The mode a configuration names, <c>complete</c> when it names none; refused with
    /// <see cref="ExamplesModeNotSupported"/> when it names another.
    /// </summary>
    public static ExamplesMode Configured(string? text) =>
        text is null
            ? Complete
            : new[] { RequiredOnly, Complete }.FirstOrDefault(mode => mode.Text == text)
              ?? throw new ExamplesModeNotSupportedException(text);
}
