package io.github.qa.foundry.domain.proposal;

/**
 * Gateway given to {@code approve}: « Write the pull request text of this
 * proposal. » Its language and wording are the team space's and the entry
 * point's; the proposal freezes it when nobody edited the description (E1.10).
 */
@FunctionalInterface
public interface PullRequestWriter {
   PullRequestText write(Proposal proposal);
}
