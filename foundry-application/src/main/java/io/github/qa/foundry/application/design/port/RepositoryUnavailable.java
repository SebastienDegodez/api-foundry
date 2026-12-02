package io.github.qa.foundry.application.design.port;

/**
 * Refusal: the forge holding the repositories (GitHub) does not answer, answers
 * an error, or none is configured. The other contract sources stay usable.
 */
public final class RepositoryUnavailable extends RuntimeException {
   public RepositoryUnavailable() {
      super("RepositoryUnavailable");
   }

   public RepositoryUnavailable(Throwable cause) {
      super("RepositoryUnavailable", cause);
   }
}
