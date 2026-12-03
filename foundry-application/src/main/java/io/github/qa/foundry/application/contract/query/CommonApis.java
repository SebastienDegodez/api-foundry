package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.OwnedApi;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * The APIs of Microcks no team owns (API ownership rule): every team audits and
 * changes them, and the Audit screen warns that they are common. None when
 * Microcks does not answer: the audits stay listed, without the warning.
 */
public final class CommonApis {
   private final ApiOwnership ownership;

   public CommonApis(ApiOwnership ownership) {
      this.ownership = ownership;
   }

   public Set<ApiIdentity> identities() {
      try {
         return ownership.imported().stream().filter(api -> api.owner().isCommon()).map(OwnedApi::api)
               .collect(Collectors.toUnmodifiableSet());
      } catch (MicrocksUnavailable unavailable) {
         return Set.of();
      }
   }
}
