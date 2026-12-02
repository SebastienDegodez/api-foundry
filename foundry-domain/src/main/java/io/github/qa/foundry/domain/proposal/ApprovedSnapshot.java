package io.github.qa.foundry.domain.proposal;

/**
 * The content of a proposal frozen at approval (P-I2): the only source of what
 * leaves Foundry.
 */
public record ApprovedSnapshot(ProposedContent content) {
   /** {@code <file-name stem>-examples.zip}. */
   public ArchiveName archiveName() {
      return content.archiveName();
   }

   public ProposedFiles files() {
      return content.files();
   }
}
