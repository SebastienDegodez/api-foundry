package io.github.qa.foundry.application.feature.scenarioworkflows;

import io.github.qa.foundry.application.teamcontext.port.TeamLinkFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;

/**
 * The links of the {@code .foundry/dictionaries/links.yaml} of Claire's team
 * (internal gateway, in-memory by policy); another team space has none. The
 * file-system reader is proven by the foundry-infrastructure tests and the
 * walking skeleton.
 */
public final class ClaireLinks implements TeamLinkFiles {
   private final TeamSpaceId teamSpaceId;
   private final List<DeclaredLink> links = new ArrayList<>();

   public ClaireLinks(TeamSpaceId teamSpaceId) {
      this.teamSpaceId = teamSpaceId;
   }

   void link(String operation, String target, String parameter, String expression) {
      LinkedHashMap<String, String> parameters = new LinkedHashMap<>();
      parameters.put(parameter, expression);
      links.add(new DeclaredLink(operation, target, parameters));
   }

   @Override
   public List<DeclaredLink> links(TeamSpaceId teamSpace) {
      return teamSpaceId.equals(teamSpace) ? List.copyOf(links) : List.of();
   }
}
