package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.domain.proposal.Reviewer;
import io.quarkus.security.identity.SecurityIdentity;
import jakarta.enterprise.context.RequestScoped;

/**
 * The person who decides in the current request: the name of the caller's OIDC
 * identity (E1.13). A translation at the boundary: no use case sees the
 * identity.
 */
@RequestScoped
public class CallerReviewer {
   private final SecurityIdentity identity;

   public CallerReviewer(SecurityIdentity identity) {
      this.identity = identity;
   }

   public Reviewer reviewer() {
      return new Reviewer(identity.getPrincipal().getName());
   }
}
