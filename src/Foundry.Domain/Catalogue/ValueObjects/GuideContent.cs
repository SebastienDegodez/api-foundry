using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The content of the file of a guide: its identity in git, which changes with it, and its size in bytes; none when the forge does not tell it before it is read.</summary>
public sealed record GuideContent(BlobId Id, long? Size);
