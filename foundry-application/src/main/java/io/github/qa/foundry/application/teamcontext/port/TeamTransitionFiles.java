package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Gateway: « Which transitions does this team space declare between the states
 * of its resources? » (E3.5, §14) The entries of its
 * {@code .foundry/dictionaries/transitions.yaml}, in file order; none when the
 * file is missing, too large, not a regular file, outside the team space's
 * folder or unreadable.
 */
public interface TeamTransitionFiles {
   List<DeclaredTransition> transitions(TeamSpaceId teamSpaceId);

   /** One entry as written: the state field, the state before and after. */
   record DeclaredTransition(String field, String from, String to) {
   }
}
