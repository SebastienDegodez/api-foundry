package io.github.qa.foundry.domain.design;

/**
 * What a consolidated document left out: the calls held out of it, and what its
 * inference did not read or did not write.
 */
public record Unread(PendingCalls pending, Omissions omissions) {
}
