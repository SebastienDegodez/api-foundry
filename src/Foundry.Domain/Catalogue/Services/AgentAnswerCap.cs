namespace Foundry.Domain.Catalogue;

/// <summary>
/// How long the context of an operation may be for an agent (FR-201): at most <see cref="Most"/> characters, under the length
/// at which agents stop reading an answer in one piece. The first examples are given in full, in the order of the page;
/// from the first one that no longer fits, each is given by its name and its facts alone. Nothing else is ever cut: a
/// description and fields longer than the cap leave no room for an example, and stay whole.
/// </summary>
public static class AgentAnswerCap
{
    /// <summary>The most characters of an answer that gives an example in full.</summary>
    public const int Most = 40_000;

    /// <summary>
    /// How many of the first examples are given in full, of which <paramref name="examples"/> are the lengths of the request
    /// and the response as written, <paramref name="around"/> the length of all the rest of the answer.
    /// </summary>
    public static int InFull(int around, IReadOnlyList<int> examples) =>
        Enumerable.Range(1, examples.Count).TakeWhile(first => around + examples.Take(first).Sum() <= Most).Count();
}
