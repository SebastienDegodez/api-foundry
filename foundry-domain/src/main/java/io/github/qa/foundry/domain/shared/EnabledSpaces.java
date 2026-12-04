package io.github.qa.foundry.domain.shared;

import java.util.Collection;
import java.util.List;
import java.util.Objects;

/**
 * The team spaces an AI provider serves, as the instance administrator enables
 * it (E4.5, §11 Isolation): every team space, or the ones named.
 */
public final class EnabledSpaces {
   private final boolean every;
   private final List<TeamSpaceId> named;

   private EnabledSpaces(boolean every, List<TeamSpaceId> named) {
      this.every = every;
      this.named = named;
   }

   /** Every team space. */
   public static EnabledSpaces every() {
      return new EnabledSpaces(true, List.of());
   }

   /** Only these team spaces. */
   public static EnabledSpaces only(Collection<TeamSpaceId> spaces) {
      return new EnabledSpaces(false, List.copyOf(spaces));
   }

   /** Whether it serves this team space. */
   public boolean admits(TeamSpaceId teamSpaceId) {
      return every || named.contains(teamSpaceId);
   }

   /** Whether it serves every team space. */
   public boolean isEvery() {
      return every;
   }

   /** The team spaces it names, in order; none when it serves every one. */
   public List<TeamSpaceId> named() {
      return named;
   }

   @Override
   public boolean equals(Object other) {
      return other instanceof EnabledSpaces spaces && every == spaces.every && named.equals(spaces.named);
   }

   @Override
   public int hashCode() {
      return Objects.hash(every, named);
   }
}
