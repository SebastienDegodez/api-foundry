package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.design.Technique;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Command: design the examples of an API Microcks imported with the selected
 * techniques and submit them for review, in the caller's team space (E1.1,
 * E1.5), when the API is the team's own or common (API ownership rule).
 */
public record ProposeImportedApiExamples(String proposalId, TeamSpaceId teamSpaceId, ApiIdentity api,
      List<Technique> techniques) {
   public ProposeImportedApiExamples {
      techniques = List.copyOf(techniques);
   }
}
