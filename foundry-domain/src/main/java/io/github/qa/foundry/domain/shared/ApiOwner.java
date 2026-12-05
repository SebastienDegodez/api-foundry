package io.github.qa.foundry.domain.shared;

import java.util.Collection;
import java.util.Comparator;
import java.util.List;

/**
 * The team spaces an API belongs to (API ownership rule, §11 Isolation): the
 * team an administrator bound the repository its Microcks importer reads to. An
 * API belongs to one team; two teams only when an administrator bound the same
 * repository to both with the same precision. An API of no repository, or of a
 * repository bound to no team space, is common: every team may change it. Every
 * team reads every API; only a team the owner admits changes it (its contract,
 * its examples, a pull request) and sees its audit. Shared kernel.
 */
public record ApiOwner(List<TeamSpaceId> teams) {
   public ApiOwner {
      teams = teams.stream().distinct().sorted(Comparator.comparing(TeamSpaceId::value)).toList();
   }

   /** No team: every team may change the API, with a warning that it is common. */
   public static ApiOwner common() {
      return new ApiOwner(List.of());
   }

   /** These team spaces, none of them: common. */
   public static ApiOwner of(Collection<TeamSpaceId> teams) {
      return new ApiOwner(List.copyOf(teams));
   }

   /** Whether no team owns the API. */
   public boolean isCommon() {
      return teams.isEmpty();
   }

   /**
    * Whether this team, and no other, owns the API: what an automatic merge into
    * its repository asks (E4.3), deny by default.
    */
   public boolean isSolely(TeamSpaceId teamSpaceId) {
      return teams.equals(List.of(teamSpaceId));
   }

   /**
    * Whether this team may change the API and see its audit: its own, or common.
    */
   public boolean admits(TeamSpaceId teamSpaceId) {
      return isCommon() || teams.contains(teamSpaceId);
   }

   /**
    * Refuses, with {@link ApiOwnedByAnotherTeam}, a change of this API by a team
    * it does not admit.
    */
   public void requireChangeBy(TeamSpaceId teamSpaceId, ApiIdentity api) {
      if (!admits(teamSpaceId)) {
         throw new ApiOwnedByAnotherTeam(api, this);
      }
   }

   /**
    * Refuses, with {@link RepositoryOwnedByAnotherTeam}, a change in this
    * repository (a proposal of its contract, a pull request onto it) by a team it
    * does not admit.
    */
   public void requireChangeBy(TeamSpaceId teamSpaceId, RepositoryName repository) {
      if (!admits(teamSpaceId)) {
         throw new RepositoryOwnedByAnotherTeam(repository, this);
      }
   }
}
