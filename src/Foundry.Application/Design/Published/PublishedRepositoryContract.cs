using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>Published language: a contract read on the main branch of the repository a team declared, its text and that repository.</summary>
public sealed record PublishedRepositoryContract(string Content, RepositoryName Repository);
