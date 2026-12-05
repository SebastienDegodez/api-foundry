package io.github.qa.foundry.application.proposal.port;

/**
 * What a forge did with a merge asked (E4.3): merged it, found its head moved
 * from the commit Foundry pushed, refused it, or took it to complete later.
 */
public enum ForgeMergeOutcome {
   MERGED, MOVED, REFUSED, PENDING
}
