namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The names git and the forges accept for a repository, a branch or a file path, kept to the characters every forge
/// reads alike: <c>/</c>-separated segments of letters, digits, <c>.</c>, <c>_</c> and <c>-</c>, none starting with
/// <c>.</c> (so never <c>.</c> nor <c>..</c>), holding <c>..</c>, nor ending with <c>.</c> or <c>.lock</c>. Shared
/// kernel.
/// </summary>
public static class GitNames
{
    /// <summary>Refuses, with <see cref="RepositoryLocationInvalidException"/>, a text that is not at least that many segments of git names.</summary>
    public static void Segments(string? text, int least) => Named(text, count => count >= least);

    /// <summary>Refuses, with <see cref="RepositoryLocationInvalidException"/>, a text that is not exactly that many segments of git names.</summary>
    public static void Exactly(string? text, int count) => Named(text, segments => segments == count);

    /// <summary>
    /// Refuses, with <see cref="RepositoryLocationInvalidException"/>, a text that is not between that least and that most
    /// segments of git names.
    /// </summary>
    public static void Between(string? text, int least, int most) => Named(text, count => count >= least && count <= most);

    private static void Named(string? text, Func<int, bool> counted)
    {
        if (text is null || !AreNames(text.Split('/'), counted))
        {
            throw new RepositoryLocationInvalidException(text ?? "null");
        }
    }

    private static bool AreNames(string[] segments, Func<int, bool> counted) => counted(segments.Length) && segments.All(IsSegment);

    private static bool IsSegment(string segment) =>
        segment.Length > 0
        && segment.All(IsNameCharacter)
        && segment[0] != '.'
        && !segment.Contains("..", StringComparison.Ordinal)
        && !segment.EndsWith('.')
        && !segment.EndsWith(".lock", StringComparison.Ordinal);

    private static bool IsNameCharacter(char character) =>
        char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-';
}
