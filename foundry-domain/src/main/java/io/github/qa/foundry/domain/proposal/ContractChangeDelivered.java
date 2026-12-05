package io.github.qa.foundry.domain.proposal;

/**
 * Domain event: a person opened the pull request that corrects or updates a
 * contract file. It carries the pull request's address, its author and time,
 * and is the audit record the contract changes journal keeps (E1.13, PRD §11
 * Audit). Unlike a decision, it is about no proposal item.
 */
public record ContractChangeDelivered(ChangedContract changed, DeliveredBy delivered) {
   /** Who opened the pull request, when, and where it is. */
   public record DeliveredBy(PullRequestAddress address, DecisionStamp stamp) {
   }
}
