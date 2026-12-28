using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The guides of an API as the last pass of the catalogue read them in its repository, in the order of the names of their files,
/// and what was left out of them: at most <see cref="Most"/> guides of at most <see cref="LongestKilobytes"/> kilobytes each.
/// </summary>
public sealed record ApiGuides(ValueList<ApiGuide> Guides, GuidesLeftOut LeftOut)
{
    public const int Most = 50;

    public const int LongestKilobytes = 200;

    private const long Longest = LongestKilobytes * 1024L;

    public static readonly ApiGuides None = new([], GuidesLeftOut.None);

    /// <summary>The guide of that file; none when the API has none.</summary>
    public ApiGuide? Named(string file) => Guides.FirstOrDefault(guide => guide.File.Name == file);

    /// <summary>The guide a reader asks for by its file or, case and the spaces around it ignored, by its title, the first of that title; none when the API has none.</summary>
    public ApiGuide? Called(string name) => Named(name) ?? Guides.FirstOrDefault(guide => string.Equals(guide.Title, name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The files of this folder to read again: the guides among the first <see cref="Most"/>, unless they are kept already or known to
    /// be too long.
    /// </summary>
    public IReadOnlyList<GuideFile> ToRead(IReadOnlyList<GuideFile> folder) => [.. FirstOf(folder).Where(file => !IsKept(file) && !IsTooLong(file))];

    /// <summary>
    /// The guides of this folder, those that did not change as they are kept and the others as they were just read. A guide that changed but
    /// was not read stays as it was kept, until a pass reads it; a new one that was not read is no guide yet.
    /// </summary>
    public ApiGuides Following(IReadOnlyList<GuideFile> folder, IReadOnlyList<ApiGuide> read)
    {
        var known = Guides.Concat(read.Where(guide => guide.Text.Size() <= Longest)).ToDictionary(guide => guide.File);
        var tooLong = read.Where(guide => guide.Text.Size() > Longest).Select(guide => guide.File).ToHashSet();
        var first = FirstOf(folder).ToLookup(file => tooLong.Contains(file) || IsTooLong(file));
        return new ApiGuides(
            [.. first[false].Select(file => known.GetValueOrDefault(file) ?? Named(file.Name)).OfType<ApiGuide>()],
            new GuidesLeftOut([.. first[true]], OrderedIn(folder).Skip(Most).Count()));
    }

    private bool IsKept(GuideFile file) => Guides.Any(guide => guide.File == file);

    private bool IsTooLong(GuideFile file) => file.Content.Size > Longest || LeftOut.TooLong.Contains(file);

    private static IEnumerable<GuideFile> FirstOf(IReadOnlyList<GuideFile> folder) => OrderedIn(folder).Take(Most);

    private static IOrderedEnumerable<GuideFile> OrderedIn(IReadOnlyList<GuideFile> folder) =>
        folder.Where(file => file.IsMarkdown()).OrderBy(file => file.Name, StringComparer.Ordinal);
}
