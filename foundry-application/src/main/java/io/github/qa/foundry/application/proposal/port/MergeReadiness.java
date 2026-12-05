package io.github.qa.foundry.application.proposal.port;

/**
 * Whether a forge would merge a pull request now (E4.3): ready (open,
 * mergeable, its required checks green), waiting (checks running or required, a
 * review required, the branch behind, a draft, an answer not given yet, a
 * completion under way), blocked (conflicts), closed without a merge, or merged
 * already.
 */
public enum MergeReadiness {
   READY, WAITING, BLOCKED, CLOSED, MERGED
}
