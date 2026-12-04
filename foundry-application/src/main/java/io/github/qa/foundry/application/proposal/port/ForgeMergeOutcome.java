package io.github.qa.foundry.application.proposal.port;

/**
 * What a forge did with a merge asked (E4.3): merged it, found its head moved
 * since it was read, or refused it.
 */
public enum ForgeMergeOutcome {
   MERGED, MOVED, REFUSED
}
