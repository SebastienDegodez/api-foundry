package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.ApiOwner;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.List;

/**
 * Which team owns each repository (API ownership rule, E5.6, §11 Isolation):
 * the team spaces every administrator's binding names. The narrowest binding
 * wins: a repository bound by name ({@code payments/order-api}) belongs to that
 * team even when another team holds its owner ({@code payments/*}); between two
 * prefixes, the longer. Two teams bound as narrowly both own it. A repository
 * no binding names is common.
 */
public final class RepositoryOwners {
   private final List<TeamBinding> bindings;

   public RepositoryOwners(List<TeamBinding> bindings) {
      this.bindings = List.copyOf(bindings);
   }

   /** No binding: every repository is common. */
   public static RepositoryOwners none() {
      return new RepositoryOwners(List.of());
   }

   /** The team spaces this repository belongs to; common when none binds it. */
   public ApiOwner ownerOf(RepositoryName repository) {
      List<TeamBinding> covering = bindings.stream().filter(binding -> binding.covers(repository)).toList();
      return ApiOwner
            .of(covering.stream().filter(binding -> narrowest(binding, covering)).map(TeamBinding::teamSpace).toList());
   }

   private static boolean narrowest(TeamBinding binding, List<TeamBinding> covering) {
      return covering.stream().noneMatch(other -> other.narrowerThan(binding));
   }
}
