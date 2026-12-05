package io.github.qa.foundry.domain.proposal;

/**
 * What pins a pull request Foundry opened (E4.3): the number the forge gave it
 * and the commit Foundry pushed as its head. An automatic merge takes only this
 * pull request at this head: the head the delivery checks and the secret check
 * saw, never a commit pushed afterwards.
 */
public record PullRequestPin(String number, MergeCommit head) {
   public PullRequestPin {
      if (number == null || number.isBlank()) {
         throw new IllegalArgumentException("A pull request has a number");
      }
   }

   /** Whether the forge names that pull request at that head. */
   public boolean pins(String otherNumber, String otherHead) {
      return number.equals(otherNumber) && head.value().equals(otherHead);
   }
}
