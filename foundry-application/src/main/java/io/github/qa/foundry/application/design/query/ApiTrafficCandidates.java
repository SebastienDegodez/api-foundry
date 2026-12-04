package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.design.ObservedCases;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ApiOwner;

/**
 * The candidate examples observed traffic gives one API (E2.3): where its
 * contract was read ({@code microcks} or {@code git}), the team spaces it
 * belongs to (API ownership rule), the contract they are attached to and the
 * classes of its calls, one candidate each with the calls it stands for
 * (E2.16). Every team sees them; only a team the owner admits, its own or any
 * for a common API, proposes them.
 */
public record ApiTrafficCandidates(ApiIdentity api, String source, ApiOwner owner, ContractDocument contract,
      ObservedCases cases) {
   public static final String GIT = "git";

   /** One candidate per class, first appeared first. */
   public ExampleSet examples() {
      return cases.candidates();
   }
}
