namespace Foundry.Domain.Catalogue;

/// <summary>
/// How long the Markdown an agent reads may be, the context of an operation (FR-201) or the changes of an API (FR-304): at most
/// <see cref="Most"/> characters, under the length at which agents stop reading an answer in one piece. Its parts, the
/// exchanges of the examples of an operation or the published guides of the changes, are given in full in their order; from
/// the first one that no longer fits, each is named without its content. A part is never cut within; a guide read alone is, after its
/// first <see cref="Most"/> characters (<see cref="StartOf"/>). Nothing else is ever cut: a description and fields, or a list of changes, longer than the cap leave no room for a part, and stay whole.
/// </summary>
public static class AgentAnswerCap
{
    /// <summary>The most characters of an answer that gives a part in full.</summary>
    public const int Most = 40_000;

    /// <summary>The first <see cref="Most"/> characters of a text, one fewer rather than half of a character written in two; the whole of a shorter one.</summary>
    public static string StartOf(string text)
    {
        if (text.Length <= Most)
        {
            return text;
        }

        return text[..(char.IsHighSurrogate(text[Most - 1]) ? Most - 1 : Most)];
    }

    /// <summary>
    /// How many of the first parts are given in full, of which <paramref name="parts"/> are the lengths as written,
    /// <paramref name="around"/> the length of all the rest of the answer.
    /// </summary>
    public static int InFull(int around, IReadOnlyList<int> parts) =>
        Enumerable.Range(1, parts.Count).TakeWhile(first => around + parts.Take(first).Sum() <= Most).Count();
}
