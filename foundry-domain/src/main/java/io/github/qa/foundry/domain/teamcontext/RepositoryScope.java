package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.GitNames;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.Locale;

/**
 * Repositories an administrator binds to a team space on one forge (E5.6, §11
 * Isolation): one repository ({@code payments/order-api},
 * {@code contoso/Payments/order-api}) or every repository under a prefix
 * ({@code payments/*}, an Azure DevOps organization {@code contoso/*} or
 * project {@code contoso/Payments/*}). Refused with
 * {@code RepositoryLocationInvalid} unless the repository, or the prefix, is
 * made of git names. Kept as its forge compares names: on GitHub, in lower
 * case. Both forges name repositories regardless of case, so a scope covers a
 * repository of its forge whatever their case: {@code Payments/*} covers
 * {@code payments/order-api}, {@code Contoso/*} covers
 * {@code contoso/Payments/order-api}. It never covers a repository of another
 * forge, whatever its segments.
 */
public record RepositoryScope(Forge forge, String pattern) {
   private static final String EVERY = "/*";

   public RepositoryScope {
      String named = String.valueOf(pattern);
      GitNames.segments(named.endsWith(EVERY) ? named.substring(0, named.length() - EVERY.length()) : named, 1);
      pattern = forge.normalized(named);
   }

   /** Whether this repository is one of the scope's, whatever their case. */
   public boolean covers(RepositoryName repository) {
      String named = repository.value().toLowerCase(Locale.ROOT);
      String scope = pattern.toLowerCase(Locale.ROOT);
      return repository.forge() == forge && (named.equals(scope)
            || scope.endsWith(EVERY) && named.startsWith(scope.substring(0, scope.length() - 1)));
   }

   /**
    * How narrowly the scope names a repository: one repository by name is the
    * narrowest; between two prefixes, the longer is narrower.
    */
   int narrowness() {
      return pattern.endsWith(EVERY) ? pattern.length() : Integer.MAX_VALUE;
   }
}
