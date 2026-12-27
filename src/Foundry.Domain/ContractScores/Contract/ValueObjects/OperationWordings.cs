namespace Foundry.Domain.ContractScores.Contract;

/// <summary>An operation, where the contract writes it, and its words.</summary>
public sealed record OperationWording(ContractPlace Place, OperationWords Words) : IPlaced;

/// <summary>The words of an operation: how it is found, and its text (its summary, else its description), none when it gives none.</summary>
public sealed record OperationWords(OperationLabel Label, string? Text);

/// <summary>How an operation is found among the others: its identifier (<c>operationId</c>), none when it gives none, and whether it is in a group (<c>tags</c>).</summary>
public sealed record OperationLabel(string? Identifier, bool Grouped);

/// <summary>The words of the operations of a contract: a word two operations share tells neither from the other.</summary>
public sealed record OperationWordings(IReadOnlyList<OperationWording> All)
{
    /// <summary>The operations whose text no other operation gives, whatever its case and its punctuation.</summary>
    internal Judgement Described() => ToldApart(operation => string.Join(' ', WordsOf(operation.Words.Text ?? string.Empty)));

    /// <summary>The operations whose identifier no other operation has.</summary>
    internal Judgement Identified() => ToldApart(operation => operation.Words.Label.Identifier?.Trim() ?? string.Empty);

    /// <summary>The operations put in a group.</summary>
    internal Judgement Grouped() => Judgement.Of(All, operation => operation.Words.Label.Grouped);

    private Judgement ToldApart(Func<OperationWording, string> word)
    {
        var used = All.Select(word).CountBy(told => told).ToDictionary();
        return Judgement.Of(All, operation => word(operation).Length > 0 && used[word(operation)] == 1);
    }

    private static string[] WordsOf(string text) =>
        new string([.. text.ToLowerInvariant().Select(letter => char.IsLetterOrDigit(letter) ? letter : ' ')])
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
}
