package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Gateway: « In which language does this team space write its pull requests? »
 * (E1.21, §11 Langues). Story #32 answers it from the {@code prLanguage} key of
 * the team space's {@code .foundry/config.yaml}. Evolution rule: additions
 * only; the question and its answer keep their meaning.
 */
public interface PullRequestLanguages {
   Language of(TeamSpaceId teamSpaceId);
}
