package io.github.qa.foundry.domain.proposal;

/**
 * Where an automatic merge stands (E4.3): awaiting the forge, merged, or
 * stopped for good.
 */
public enum MergeState {
   AWAITING, MERGED, STOPPED
}
