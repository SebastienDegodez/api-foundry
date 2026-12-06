using Foundry.Domain.SharedKernel;
namespace Foundry.Domain.Design;

/// <summary>
/// The AI outputs already written for an API (E1.7, 2nd sentence): « written once and regenerated only on request ».
/// An operation whose gaps are asked as they were (<see cref="OperationPrint"/>) takes its written answers again,
/// without asking the AI; only the operations never answered, or changed since, are asked (<see cref="Unwritten"/>),
/// and every one when the model or the skills sent changed (<see cref="AskedWith"/>). A written answer is untrusted as
/// any other: the design keeps it only when the field's schema accepts it
/// (<see cref="ValueGaps.Filled(IReadOnlyList{GapAnswer?})"/>).
/// </summary>
public sealed class WrittenAiOutputs
{
    private readonly OrderedDictionary<OperationKey, AnsweredOperation> operations = [];

    /// <summary>These outputs, the last one of an operation kept.</summary>
    public WrittenAiOutputs(IEnumerable<AnsweredOperation> operations)
    {
        foreach (var written in operations)
        {
            this.operations[written.Print.Operation] = written;
        }
    }

    /// <summary>The written operations.</summary>
    public IReadOnlyList<AnsweredOperation> Operations => [.. operations.Values];

    /// <summary>No output written yet.</summary>
    public static WrittenAiOutputs None() => new([]);

    /// <summary>
    /// The gaps the AI is to be asked about: every gap of each operation not written with the print the design and
    /// what the AI is asked with give it now, in their order.
    /// </summary>
    public IReadOnlyList<ValueField> Unwritten(IReadOnlyList<ValueField> gaps, AskedWith askedWith) =>
        [.. gaps.Where(gap => Written(gap.Operation, gaps, askedWith) is null)];

    /// <summary>
    /// Each gap with its answer, in their order: the answer just given for a gap asked, the written answer for any other.
    /// </summary>
    public IReadOnlyList<AnsweredGap> Answers(IReadOnlyList<ValueField> gaps, AskedWith askedWith, IReadOnlyList<AnsweredGap> asked)
    {
        var fresh = Fresh(asked);
        return
        [
            .. gaps.Select(gap => new AnsweredGap(
                gap,
                fresh.TryGetValue(gap.Address, out var answer) ? answer : Written(gap.Operation, gaps, askedWith)?.AnswerOf(gap))),
        ];
    }

    /// <summary>
    /// These outputs, where each operation asked is written again with the answers just given that its gaps' schemas
    /// accept (<see cref="ProposedValue"/>), and its print: the next design asking the same with the same model and
    /// skills takes them again. A refused answer is not written: its gap stays unanswered until the operation changes
    /// or a person asks for the AI again.
    /// </summary>
    public WrittenAiOutputs With(IReadOnlyList<AnsweredGap> asked, AskedWith askedWith)
    {
        var next = new OrderedDictionary<OperationKey, AnsweredOperation>();
        foreach (var (key, value) in operations)
        {
            next[key] = value;
        }
        foreach (var operation in asked.Select(answered => answered.Gap.Operation).Distinct())
        {
            next[operation] = Rewritten(operation, asked, askedWith);
        }
        return new WrittenAiOutputs(next.Values);
    }

    private static AnsweredOperation Rewritten(OperationKey operation, IReadOnlyList<AnsweredGap> asked, AskedWith askedWith) =>
        new(
            OperationPrint.Of(operation, [.. asked.Select(answered => answered.Gap)], askedWith),
            asked.Where(answered => answered.Gap.Operation.Equals(operation) && answered.Accepted())
                .ToDictionary(answered => answered.Gap.Path, answered => answered.Answer!));

    private AnsweredOperation? Written(OperationKey operation, IReadOnlyList<ValueField> gaps, AskedWith askedWith) =>
        operations.GetValueOrDefault(operation) is { } written && written.Print.Equals(OperationPrint.Of(operation, gaps, askedWith))
            ? written
            : null;

    private static Dictionary<FieldAddress, GapAnswer?> Fresh(IReadOnlyList<AnsweredGap> asked)
    {
        var fresh = new Dictionary<FieldAddress, GapAnswer?>();
        foreach (var answered in asked)
        {
            fresh[answered.Gap.Address] = answered.Answer;
        }
        return fresh;
    }
}
