package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.GitNames;
import io.github.qa.foundry.domain.shared.RepositoryName;

/**
 * Repositories an administrator binds to a team space on one forge (E5.6, §11
 * Isolation): one repository ({@code payments/order-api}) or every repository
 * under a prefix ({@code payments/*}). Refused with
 * {@code RepositoryLocationInvalid} unless the repository, or the prefix, is
 * made of git names. Kept as its forge compares names: on GitHub, in lower
 * case, so {@code Payments/*} covers {@code payments/order-api}.
 */
public record RepositoryScope(Forge forge, String pattern) {
   private static final String EVERY = "/*";

   public RepositoryScope {
      String named = String.valueOf(pattern);
      GitNames.segments(named.endsWith(EVERY) ? named.substring(0, named.length() - EVERY.length()) : named, 1);
      pattern = forge.normalized(named);
   }

   /** Whether this repository is one of the scope's. */
   public boolean covers(RepositoryName repository) {
      return repository.forge() == forge && (repository.value().equals(pattern)
            || pattern.endsWith(EVERY) && repository.value().startsWith(pattern.substring(0, pattern.length() - 1)));
   }

   /**
    * How narrowly the scope names a repository: one repository by name is the
    * narrowest; between two prefixes, the longer is narrower.
    */
   int narrowness() {
      return pattern.endsWith(EVERY) ? pattern.length() : Integer.MAX_VALUE;
   }
}
