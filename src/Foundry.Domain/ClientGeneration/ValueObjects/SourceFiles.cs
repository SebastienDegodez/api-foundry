namespace Foundry.Domain.ClientGeneration;

/// <summary>The files of the consumer's code Foundry may change, first-class collection (FR-505).</summary>
public sealed class SourceFiles(IEnumerable<SourceFile> files)
{
    private readonly Dictionary<RepositoryPath, SourceFile> files = files.ToDictionary(file => file.Path);

    /// <summary>The file at this path; none when Foundry does not change it.</summary>
    internal SourceFile? At(RepositoryPath path) => files.GetValueOrDefault(path);
}
