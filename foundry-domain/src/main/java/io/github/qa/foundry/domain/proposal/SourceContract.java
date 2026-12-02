package io.github.qa.foundry.domain.proposal;

/**
 * The contract a proposal is designed from: its name or path and its content.
 * The checks of E1.10 read it; it is never delivered.
 */
public record SourceContract(DocumentPath path, DocumentText content) {
   public SourceContract(String path, String content) {
      this(new DocumentPath(path), new DocumentText(content));
   }
}
