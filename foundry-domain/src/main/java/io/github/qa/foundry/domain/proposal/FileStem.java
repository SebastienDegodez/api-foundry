package io.github.qa.foundry.domain.proposal;

/** The file-name stem of what a proposal delivers: {@code api-pastry-2.0}. */
public record FileStem(String value) {
   /** {@code <file-name stem>-examples.zip}. */
   ArchiveName archiveName() {
      return new ArchiveName(value + "-examples.zip");
   }
}
