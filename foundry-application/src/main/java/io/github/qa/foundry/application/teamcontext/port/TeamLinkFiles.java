package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.SequencedMap;

/**
 * Gateway: « Which links does this team space declare between its operations? »
 * (E3.4) The entries of its {@code .foundry/dictionaries/links.yaml}, in file
 * order; none when the file is missing, too large, outside the team space's
 * folder or unreadable.
 */
public interface TeamLinkFiles {
   List<DeclaredLink> links(TeamSpaceId teamSpaceId);

   /**
    * One entry as written: the operation, the target and each parameter's runtime
    * expression, in file order.
    */
   record DeclaredLink(String operation, String target, SequencedMap<String, String> parameters) {
   }
}
