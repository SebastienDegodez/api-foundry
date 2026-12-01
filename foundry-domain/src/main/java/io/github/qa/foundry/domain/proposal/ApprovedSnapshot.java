package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * The content of a proposal frozen at approval (P-I2): the only source of what
 * leaves Foundry.
 */
public record ApprovedSnapshot(ProposedContent content) {

   /** {@code <file-name stem>-examples.zip}. */
   public ArchiveName archiveName() {
      return new ArchiveName(content.subject().fileStem() + "-examples.zip");
   }

   public List<ProposedFile> files() {
      return content.files();
   }
}
