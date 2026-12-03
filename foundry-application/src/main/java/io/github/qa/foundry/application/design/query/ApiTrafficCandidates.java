package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * The candidate examples observed traffic gives one API of the team space
 * (E2.3): the contract they are attached to, where it was read
 * ({@code microcks} or {@code git}) and whether the team space owns it: an API
 * of a repository its administrator bound to it is its own. Any other API's
 * owner is unknown to Foundry until ownership is decided across team spaces:
 * its candidates are shown, never proposed.
 */
public record ApiTrafficCandidates(ApiIdentity api, String source, ContractDocument contract, ExampleSet examples) {
   public static final String GIT = "git";

   /** Read from a repository bound to the team space: the team's own API. */
   public boolean owned() {
      return GIT.equals(source);
   }
}
