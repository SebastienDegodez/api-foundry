package io.github.qa.foundry.domain.proposal;

import java.util.Optional;

/**
 * The content of a proposal frozen at approval (P-I2), with the pull request
 * description a person wrote, if any (P-I6): the only source of what leaves
 * Foundry.
 */
public record ApprovedSnapshot(ProposedContent content, Optional<PullRequestText> description) {
   /** {@code <file-name stem>-examples.zip}. */
   public ArchiveName archiveName() {
      return content.archiveName();
   }

   public ProposedFiles files() {
      return content.files();
   }
}
