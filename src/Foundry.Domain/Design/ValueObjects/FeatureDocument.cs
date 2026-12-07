using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A Gherkin feature file as Foundry receives it: its repository path (<c>features/pastry.feature</c>) and its text
/// (E1.1, E1.3). Source-neutral: an uploaded file today, a file read from the forge later. Foundry only reads it, never
/// writes it.
/// </summary>
public sealed record FeatureDocument
{
    /// <summary>The reason given when the path is blank.</summary>
    public const string PathBlank = "feature-document-has-a-path";

    /// <summary>The reason given when the content is blank.</summary>
    public const string ContentBlank = "feature-document-has-a-content";

    public FeatureDocument(string path, string content)
    {
        Path = string.IsNullOrWhiteSpace(path) ? throw new ArgumentException(PathBlank, nameof(path)) : path;
        Content = string.IsNullOrWhiteSpace(content) ? throw new ArgumentException(ContentBlank, nameof(content)) : content;
    }

    public string Path { get; }

    public string Content { get; }
}
