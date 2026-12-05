package io.github.qa.foundry.domain.shared;

import java.util.Collection;
import java.util.Comparator;
import java.util.List;
import java.util.Objects;

/**
 * The team spaces an API belongs to (API ownership rule, §11 Isolation): the
 * team an administrator bound the repository its Microcks importer reads to. An
 * API belongs to one team; two teams only when an administrator bound the same
 * repository to both with the same precision. An API of no repository, or of a
 * repository bound to no team space, is common: every team may change it. Every
 * team reads every API; only a team the owner admits changes it (its contract,
 * its examples, a pull request) and sees its audit. An owner that cannot be
 * told (an importer of a bound repository lost its link to the APIs it imports)
 * admits no team: the API is never common by default. Shared kernel.
 */
public record ApiOwner(List<TeamSpaceId> teams, OwnerKnowledge knowledge) {
   public ApiOwner {
      Objects.requireNonNull(knowledge, "knowledge");
      if (knowledge == OwnerKnowledge.UNKNOWN && !teams.isEmpty()) {
         throw new IllegalArgumentException("an unknown owner names no team");
      }
      teams = teams.stream().distinct().sorted(Comparator.comparing(TeamSpaceId::value)).toList();
   }

   /** No team: every team may change the API, with a warning that it is common. */
   public static ApiOwner common() {
      return of(List.of());
   }

   /** These team spaces, none of them: common. */
   public static ApiOwner of(Collection<TeamSpaceId> teams) {
      return new ApiOwner(List.copyOf(teams), OwnerKnowledge.KNOWN);
   }

   /**
    * An owner Foundry cannot tell: no team changes the API or sees its audit until
    * it can.
    */
   public static ApiOwner unknown() {
      return new ApiOwner(List.of(), OwnerKnowledge.UNKNOWN);
   }

   /** Whether no team owns the API, as far as Foundry knows. */
   public boolean isCommon() {
      return isKnown() && teams.isEmpty();
   }

   /** Whether Foundry cannot tell who owns the API. */
   public boolean isUnknown() {
      return knowledge == OwnerKnowledge.UNKNOWN;
   }

   /**
    * Whether this team, and no other, owns the API: what an automatic merge into
    * its repository asks (E4.3), deny by default.
    */
   public boolean isSolely(TeamSpaceId teamSpaceId) {
      return teams.equals(List.of(teamSpaceId));
   }

   /**
    * Whether this team may change the API and see its audit: its own, or common;
    * never when the owner is unknown.
    */
   public boolean admits(TeamSpaceId teamSpaceId) {
      return isCommon() || isKnown() && teams.contains(teamSpaceId);
   }

   /**
    * Refuses a change of this API by a team it does not admit: with
    * {@link ApiOwnerUnknown} when the owner is unknown, with
    * {@link ApiOwnedByAnotherTeam} otherwise.
    */
   public void requireChangeBy(TeamSpaceId teamSpaceId, ApiIdentity api) {
      if (isUnknown()) {
         throw new ApiOwnerUnknown(api);
      }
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

   private boolean isKnown() {
      return knowledge == OwnerKnowledge.KNOWN;
   }
}
