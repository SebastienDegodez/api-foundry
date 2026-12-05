package io.github.qa.foundry.domain.proposal;

import java.util.Locale;

/**
 * Why the team's rule of automatic merge keeps a proposal's pull request from
 * being merged, or gives it up (E4.3, E1.13): the rule is off, the repository
 * is not the team's own, the proposal is not approved, an item is not the
 * rule's (a person decided it, it was withdrawn, or there is none) or the
 * producer reported something, a check of E1.10 fails, the pull request is
 * closed, the forge reports conflicts or refuses the merge, the pull request is
 * not the one Foundry opened at the head it pushed (a commit pushed since, a
 * pull request reopened or opened anew), the repository is bound to other teams
 * too, the merge awaited the forge longer than allowed, the pull request's base
 * is no longer the branch Foundry opened it on, or a person merged it before
 * the rule asked the forge to.
 */
public enum MergeStopCause {
   RULE_OFF, NOT_TEAM_REPOSITORY, NOT_APPROVED, NOT_ACCEPTED_BY_RULE, PRODUCER_REPORTS, CHECK_FAILED, PULL_REQUEST_CLOSED, FORGE_CONFLICT, FORGE_REFUSED, HEAD_CHANGED, SHARED_REPOSITORY, EXPIRED, BASE_CHANGED, MERGED_BY_PERSON;

   /** Its code, as the journal and the screens read it: {@code rule-off}. */
   public String code() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }
}
