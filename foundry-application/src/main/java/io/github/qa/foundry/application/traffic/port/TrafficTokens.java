package io.github.qa.foundry.application.traffic.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.TrafficToken;
import java.util.Optional;

/**
 * The team tokens an administrator issued: each designates exactly one team
 * space (E2.7). Never logs nor returns a token it was not asked for.
 */
public interface TrafficTokens {
   /** The team space the token designates; none for a token not issued. */
   Optional<TeamSpaceId> teamSpaceOf(TrafficToken token);

   /** The token issued to the team space, if any. */
   Optional<TrafficToken> tokenOf(TeamSpaceId teamSpaceId);
}
