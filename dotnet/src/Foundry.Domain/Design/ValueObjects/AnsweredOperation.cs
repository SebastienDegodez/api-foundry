namespace Foundry.Domain.Design;

/// <summary>
/// The AI's answers about one operation, as they were written (E1.7): the print of what it was asked, and its answer
/// for each gap it answered, by path. A gap it did not answer has none: it is not asked again until the operation
/// changes or a person asks for the AI again.
/// </summary>
public sealed class AnsweredOperation
{
    private readonly Dictionary<ValuePath, GapAnswer> answers;

    public AnsweredOperation(OperationPrint print, IEnumerable<KeyValuePair<ValuePath, GapAnswer>> answers)
    {
        Print = print;
        this.answers = new Dictionary<ValuePath, GapAnswer>(answers);
    }

    public OperationPrint Print { get; }

    /// <summary>The answers, by path of their gap.</summary>
    public IReadOnlyDictionary<ValuePath, GapAnswer> Answers => answers;

    internal GapAnswer? AnswerOf(ValueField gap) => answers.GetValueOrDefault(gap.Path);
}
