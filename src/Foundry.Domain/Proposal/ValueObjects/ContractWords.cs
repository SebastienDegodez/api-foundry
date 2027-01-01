using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The text of a contract, and the same text with every character of its comments hidden, where a passage is looked for: an agent never
/// learns, by what it proposes, what a comment says.
/// </summary>
public sealed record ContractWords(string Text, string Searched)
{
    /// <summary>
    /// The contract once changed. Each edit names a passage found exactly once (<see cref="EvolutionPassageNotFoundException"/>,
    /// <see cref="EvolutionPassageAmbiguousException"/>), that no other edit touches (<see cref="EvolutionEditsOverlapException"/>), and that it
    /// changes (<see cref="EvolutionChangesNothingException"/>).
    /// </summary>
    public ContractRevision RevisedBy(ValueList<ContractEdit> edits)
    {
        PlacedEdit[] placed = [.. edits.Index().Select(edit => new PlacedEdit(StartOf(edit.Item, edit.Index + 1), edit.Item))];
        RequireApart(placed);
        return new(Text, new(placed));
    }

    private int StartOf(ContractEdit edit, int number)
    {
        if (edit.Before == edit.After)
        {
            throw new EvolutionChangesNothingException(number);
        }

        var only = PlaceOf(edit.Before, 0) ?? throw new EvolutionPassageNotFoundException(number);
        return PlaceOf(edit.Before, only + 1) is null ? only : throw new EvolutionPassageAmbiguousException(number);
    }

    /// <summary>The next place the passage stands at in both texts: one that names what hides a comment stands nowhere.</summary>
    private int? PlaceOf(string passage, int from)
    {
        var at = Searched.IndexOf(passage, from, StringComparison.Ordinal);
        while (at >= 0 && string.CompareOrdinal(Text, at, passage, 0, passage.Length) != 0)
        {
            at = Searched.IndexOf(passage, at + 1, StringComparison.Ordinal);
        }

        return at < 0 ? null : at;
    }

    private static void RequireApart(PlacedEdit[] placed)
    {
        var inOrder = placed.Index().OrderBy(edit => edit.Item.Start).ToArray();
        foreach (var (former, next) in inOrder.Zip(inOrder.Skip(1)).Where(pair => pair.First.Item.End > pair.Second.Item.Start))
        {
            throw new EvolutionEditsOverlapException(former.Index + 1, next.Index + 1);
        }
    }
}
