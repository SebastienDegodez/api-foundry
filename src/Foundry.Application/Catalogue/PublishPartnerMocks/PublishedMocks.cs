using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>An API open to a company, and the instant of the last decision that changes its mock.</summary>
internal sealed record OpenedMock(PartnerOpening Opening, DateTimeOffset DecidedAt)
{
    internal PartnerMockName Name => PartnerMockName.Of(Opening.Api, Opening.Company);
}

/// <summary>
/// What the sandbox repository must hold (FR-604): the files of the mocks to serve, and the mocks <paramref name="Held"/> as
/// they are for want of knowing better. Any other mock is removed: that of a company withdrawn, of an API closed, private, gone,
/// or that could not be written. A mock written before the last decision is held for a while, the next pass writing it again;
/// past that delay it is removed, since it may hold what the owner team masked. The mocks of a company that cannot be read are
/// held too, those the journal closed excepted.
/// </summary>
internal sealed record PublishedMocks(IReadOnlyList<SandboxText> Files, IReadOnlySet<PartnerMockName> Held)
{
    /// <summary>How long what was written before a decision may stay: several passes of the views, far below the delay a partner is promised.</summary>
    internal static readonly TimeSpan Patience = TimeSpan.FromMinutes(5);

    internal static PublishedMocks None { get; } = new([], new HashSet<PartnerMockName>());

    /// <summary>These, and those of the APIs open to a company among the mocks last written for it.</summary>
    internal PublishedMocks And(IReadOnlyCollection<OpenedMock> open, PartnerMocks? written, DateTimeOffset now) => new(
        [.. Files, .. open.Select(opened => (Opened: opened, Mock: written?.Of(opened.Opening.Api))).Where(read => read.Mock?.Dates.DecidedAt == read.Opened.DecidedAt).SelectMany(read => FilesOf(read.Mock!))],
        Held.Concat(open.Where(opened => IsHeld(opened, written, now)).Select(opened => opened.Name)).ToHashSet());

    private static bool IsHeld(OpenedMock opened, PartnerMocks? written, DateTimeOffset now) =>
        written is null || (written.Of(opened.Opening.Api)?.Dates.DecidedAt != opened.DecidedAt && now - opened.DecidedAt < Patience);

    private static IEnumerable<SandboxText> FilesOf(PartnerMock mock) =>
    [
        new SandboxText(SandboxTree.FolderOf(mock.Name) + PartnerMockFiles.ContractFile, mock.Files.Contract),
        new SandboxText(SandboxTree.FolderOf(mock.Name) + PartnerMockFiles.ExamplesFile, mock.Files.Examples),
    ];
}
