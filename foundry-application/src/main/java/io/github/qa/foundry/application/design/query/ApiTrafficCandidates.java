package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * The candidate examples observed traffic gives one API of the team space
 * (E2.3): the contract they are attached to, where it was read
 * ({@code microcks} or {@code git}) and whether the API is common: no team
 * space owns it through a repository its administrator bound, so every team may
 * propose examples for it, warned that it is common.
 */
public record ApiTrafficCandidates(ApiIdentity api, String source, ContractDocument contract, ExampleSet examples) {
   public static final String GIT = "git";

   /**
    * An API read only from Microcks: no repository bound to the team space holds
    * it, so it is common.
    */
   public boolean common() {
      return !GIT.equals(source);
   }
}
