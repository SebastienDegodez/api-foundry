package io.github.qa.foundry.domain.proposal;

/**
 * Where an automatic merge stands (E4.3): awaiting the forge, merging (the rule
 * asked the forge to merge, the forge has not confirmed it yet), merged, or
 * stopped for good.
 */
public enum MergeState {
   AWAITING, MERGING, MERGED, STOPPED
}
