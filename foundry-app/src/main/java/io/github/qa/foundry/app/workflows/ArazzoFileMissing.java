package io.github.qa.foundry.app.workflows;

/**
 * Refusal of a request that carries no Arazzo document in its multipart field
 * {@code arazzo}: a bad request, never a server error.
 */
public final class ArazzoFileMissing extends RuntimeException {
   public ArazzoFileMissing() {
      super("ArazzoFileMissing");
   }
}
