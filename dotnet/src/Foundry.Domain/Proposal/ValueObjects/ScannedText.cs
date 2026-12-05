namespace Foundry.Domain.Proposal;

/// <summary>A text the checks read for secrets: a file or a part of the pull request.</summary>
internal sealed record ScannedText(DocumentPath Path, DocumentText Text)
{
    internal ScannedText(string path, string text)
        : this(new DocumentPath(path), new DocumentText(text))
    {
    }
}
