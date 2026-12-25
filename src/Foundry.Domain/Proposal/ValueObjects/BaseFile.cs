using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

public sealed record BaseFile(string Path, BlobId Blob);
