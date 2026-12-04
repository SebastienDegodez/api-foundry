package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** Published query: which AI provider the team space chose (E4.5). */
public record RetrieveAiChoice(TeamSpaceId teamSpaceId) {
}
