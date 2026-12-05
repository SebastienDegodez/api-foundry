using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Languages;

/// <summary>
/// Gateway: « In which language does this team space write its pull requests? » (E1.21, §11 Langues). Evolution rule:
/// additions only; the question and its answer keep their meaning.
/// </summary>
public interface IPullRequestLanguages
{
    Language PullRequestLanguage(TeamSpaceId teamSpaceId);
}
