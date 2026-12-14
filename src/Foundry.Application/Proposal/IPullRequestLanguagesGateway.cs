using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Gateway: « In which language does this team space write its pull requests? » (E1.21, §11 Langues). Story #32
/// answers it from the <c>prLanguage</c> key of the team space's <c>.foundry/config.yaml</c>. Evolution rule: additions
/// only; the question and its answer keep their meaning.
/// </summary>
public interface IPullRequestLanguagesGateway
{
    Language Of(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="Of"/>: the same language, read without blocking.</summary>
    ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
