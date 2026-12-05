namespace Foundry.Domain.Proposal;

/// <summary>
/// The contract a proposal is designed from: its name or path and its content. The checks of E1.10 read it; it is
/// never delivered.
/// </summary>
public sealed record SourceContract(DocumentPath Path, DocumentText Content)
{
    public SourceContract(string path, string content)
        : this(new DocumentPath(path), new DocumentText(content))
    {
    }
}
