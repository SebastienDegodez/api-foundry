using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>A contract and the edits placed in it: what it becomes, and how each change reads.</summary>
public sealed record ContractRevision(string Contract, ValueList<PlacedEdit> Edits)
{
    /// <summary>The lines given before and after a change, so that its reviewer knows where it is.</summary>
    private const int LinesAround = 3;

    /// <summary>The longest text given around a change: beyond, as in a contract written on one line, the passage is given alone.</summary>
    private const int LongestAround = 20_000;

    /// <summary>The contract once every edit is made; the last of them first, so that the others stay where they are.</summary>
    public string Revised() => Edits.OrderByDescending(edit => edit.Start).Aggregate(Contract, (text, edit) => edit.AppliedTo(text, 0, text.Length));

    public ValueList<EvolutionChange> Changes() => new(Edits.Select(edit => new EvolutionChange(edit.Edit, PassageOf(edit))));

    private ChangedPassage PassageOf(PlacedEdit edit)
    {
        var (from, to) = AroundOf(edit);
        return new(1 + Contract.AsSpan(0, from).Count('\n'), new FileRevision(Contract[from..to], edit.AppliedTo(Contract, from, to)).Differences());
    }

    private (int From, int To) AroundOf(PlacedEdit edit)
    {
        var from = Enumerable.Range(0, LinesAround).Aggregate(LineStart(edit.Start), (start, _) => LineStart(start - 1));
        var to = Enumerable.Range(0, LinesAround).Aggregate(LineEnd(edit.End - 1), (end, _) => LineEnd(end));
        return to - from - edit.Edit.Before.Length > LongestAround ? (edit.Start, edit.End) : (from, to);
    }

    private int LineStart(int position) => Contract.LastIndexOf('\n', Math.Max(0, position - 1), Math.Max(0, position)) + 1;

    /// <summary>After the end of the line this position is in.</summary>
    private int LineEnd(int position) => Contract.IndexOf('\n', position) is >= 0 and var end ? end + 1 : Contract.Length;
}
