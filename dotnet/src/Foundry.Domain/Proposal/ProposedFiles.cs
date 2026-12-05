using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The files a proposal delivers, in submission order.</summary>
public sealed class ProposedFiles : IEnumerable<ProposedFile>, IEquatable<ProposedFiles>
{
    private readonly ValueList<ProposedFile> files;

    public ProposedFiles(IEnumerable<ProposedFile> files)
    {
        this.files = new ValueList<ProposedFile>(files);
    }

    public IReadOnlyList<string> Paths()
    {
        return [.. files.Select(file => file.Path)];
    }

    public IEnumerator<ProposedFile> GetEnumerator() => files.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Equals(ProposedFiles? other) => other is not null && files.Equals(other.files);

    public override bool Equals(object? obj) => Equals(obj as ProposedFiles);

    public override int GetHashCode() => files.GetHashCode();
}
