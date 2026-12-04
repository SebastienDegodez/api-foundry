package io.github.qa.foundry.application.proposal.port;

/**
 * Read model: what a forge reports of a pull request (E4.3): its number on the
 * forge, the commit at its head, whether it would merge it now, and its own
 * words on why not.
 */
public record ForgePullRequestStatus(String number, String head, MergeReadiness readiness, String words) {
   /** No open pull request from that branch onto that base. */
   public static ForgePullRequestStatus closed(String words) {
      return new ForgePullRequestStatus("", "", MergeReadiness.CLOSED, words);
   }
}
