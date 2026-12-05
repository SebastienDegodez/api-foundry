package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.Optional;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the coverage of each contract this team space owns or shares by its
 * traffic, in both directions (E2.18); of one API only when it names one, so
 * that the update of a contract never misses it past the contracts one answer
 * measures.
 */
public record MeasureContractCoverage(TeamSpaceId teamSpaceId, Optional<ApiIdentity> only) {
   public MeasureContractCoverage(TeamSpaceId teamSpaceId) {
      this(teamSpaceId, Optional.empty());
   }

   /** The coverage of this API alone. */
   public static MeasureContractCoverage of(TeamSpaceId teamSpaceId, ApiIdentity api) {
      return new MeasureContractCoverage(teamSpaceId, Optional.of(api));
   }
}
