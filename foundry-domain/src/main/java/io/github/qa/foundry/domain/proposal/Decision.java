package io.github.qa.foundry.domain.proposal;

/**
 * The state of a review item under human decision (E1.5, E1.13): pending until
 * a person accepts or rejects it, or until the explicit rule of the team
 * accepts it automatically (E4.3), withdrawn when a person cancels that
 * acceptance after approval (E4.3); what the journal records is a
 * {@link VerdictKind}.
 */
public enum Decision {
   PENDING, ACCEPTED, AUTOMATICALLY_ACCEPTED, REJECTED, WITHDRAWN;

   /**
    * Whether the example of an item so decided counts as one that leaves: every
    * item but a rejected or a withdrawn one (E1.13, E4.3).
    */
   public boolean leaves() {
      return this != REJECTED && this != WITHDRAWN;
   }
}
