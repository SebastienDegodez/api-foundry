namespace Foundry.Domain.Design;

/// <summary>
/// The examples of a design as they are written (E4.4): those holding a value the AI proposed apart, in the AI examples
/// file (<see cref="AiExamplesFile"/>), the others in the examples file. The examples file is left out only when every
/// example went to the AI file; the AI file only when no example holds a value the AI proposed.
/// </summary>
public sealed record SeparatedExamples(ExampleSet Plain, ExampleSet SuggestedByAi)
{
    public static SeparatedExamples Of(ExampleSet examples) => new(examples.WithoutAi(), examples.SuggestedByAi());

    /// <summary>Whether the examples file is written: some example holds no AI value, or none holds one.</summary>
    public bool WritesExamplesFile() => !Plain.IsEmpty() || SuggestedByAi.IsEmpty();

    /// <summary>Whether the AI examples file is written: some example holds a value the AI proposed.</summary>
    public bool WritesAiFile() => !SuggestedByAi.IsEmpty();
}
