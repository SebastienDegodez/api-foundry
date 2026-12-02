package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.shared.Language;
import java.util.List;

/**
 * Read model of a pull request description (E1.10, E1.20, E1.21): the team
 * space's language, what it describes, and its text: written by Foundry from
 * that content, or the text a person edited, or the one frozen at approval.
 * This text is what a pull request carries.
 *
 * @param edited
 *           whether the text is no longer written from the content: a person
 *           edited it, or the approval froze it
 */
public record PullRequestDescription(Language language, Content content, PullRequestText text, boolean edited) {

   /**
    * What the description tells: the subject, the repository paths of the files
    * that would leave, the number of examples delivered and their changes grouped
    * by severity, breaking first; a rejected item is left out (E1.13).
    */
   public record Content(ProposalSubject subject, List<String> filePaths, int itemCount, List<SeverityGroup> groups) {
      public Content {
         filePaths = List.copyOf(filePaths);
         groups = List.copyOf(groups);
      }
   }

   /** The changes of one severity, in proposal order (E1.20). */
   public record SeverityGroup(Severity severity, List<ReviewItemKey> changes) {
      public SeverityGroup {
         changes = List.copyOf(changes);
      }
   }

   public ProposalSubject subject() {
      return content.subject();
   }

   public List<String> filePaths() {
      return content.filePaths();
   }

   public int itemCount() {
      return content.itemCount();
   }

   public List<SeverityGroup> groups() {
      return content.groups();
   }
}
