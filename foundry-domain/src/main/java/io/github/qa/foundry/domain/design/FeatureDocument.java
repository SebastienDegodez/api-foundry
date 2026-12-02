package io.github.qa.foundry.domain.design;

/**
 * A Gherkin feature file as Foundry receives it: its repository path
 * ({@code features/pastry.feature}) and its text (E1.1, E1.3). Source-neutral:
 * an uploaded file today, a file read from the forge later. Foundry only reads
 * it, never writes it.
 */
public record FeatureDocument(String path, String content) {
   public FeatureDocument {
      if (path == null || path.isBlank()) {
         throw new IllegalArgumentException("A feature document has a path");
      }
      if (content == null || content.isBlank()) {
         throw new IllegalArgumentException("A feature document has a content");
      }
   }
}
