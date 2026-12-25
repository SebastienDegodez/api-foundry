using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A file of the sandbox repository: its path and the identity git gives its content.</summary>
public sealed record SandboxFile(string Path, BlobId Blob);
