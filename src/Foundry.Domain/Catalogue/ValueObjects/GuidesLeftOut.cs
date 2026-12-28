using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>What is not kept of the guides of an API: the files too long, and how many come after the last one kept. Its owner team is told.</summary>
public sealed record GuidesLeftOut(ValueList<RepositoryFile> TooLong, int TooMany)
{
    public static readonly GuidesLeftOut None = new([], 0);

    public bool Any => TooLong.Count > 0 || TooMany > 0;
}
