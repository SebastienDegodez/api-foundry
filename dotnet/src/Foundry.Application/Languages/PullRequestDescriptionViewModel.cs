using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Languages;

/// <summary>
/// What a pull request description tells (E1.10, E1.21): the team space's language and the repository paths of the files
/// that would leave, never translated.
/// </summary>
public sealed record PullRequestDescriptionViewModel(Language Language, IReadOnlyList<string> FilePaths);
