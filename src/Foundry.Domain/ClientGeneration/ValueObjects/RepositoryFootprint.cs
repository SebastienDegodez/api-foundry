namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The footprint of the files of a repository at one moment (FR-408, FR-401, EP-004-S09 Q4): the mark of each file, by its
/// path. Foundry takes it before the generator runs and after: only the folder of the client may change, a contract choosing
/// neither the names nor the place of the code generated.
/// </summary>
public sealed class RepositoryFootprint
{
    private readonly IReadOnlyDictionary<RepositoryPath, FileMark> marks;

    public RepositoryFootprint(IReadOnlyDictionary<RepositoryPath, FileMark> marks)
    {
        ArgumentNullException.ThrowIfNull(marks);
        this.marks = marks;
    }

    /// <summary>
    /// Refuses with <see cref="ClientWrittenOutsideItsFolderException"/> when a file outside <paramref name="folder"/>
    /// (<c>src/Generated/HostileApi</c>) was created, changed or removed between this footprint and <paramref name="after"/>,
    /// naming each one in ordinal order.
    /// </summary>
    public void RequireUnchangedOutside(RepositoryFootprint after, RepositoryPath folder)
    {
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(folder);
        var touched = marks.Keys.Union(after.marks.Keys)
            .Where(path => !path.IsIn(folder) && MarkOf(path) != after.MarkOf(path))
            .OrderBy(path => path.Value, StringComparer.Ordinal)
            .ToList();
        if (touched.Count > 0)
        {
            throw new ClientWrittenOutsideItsFolderException(folder, touched);
        }
    }

    private FileMark? MarkOf(RepositoryPath path) => marks.GetValueOrDefault(path);
}
