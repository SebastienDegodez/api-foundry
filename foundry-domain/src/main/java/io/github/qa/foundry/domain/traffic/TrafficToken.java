package io.github.qa.foundry.domain.traffic;

/**
 * The team token a Collector sends in the {@code x-foundry-token} header of its
 * exports: it designates exactly one team space (E2.7). At least 16 characters
 * and no space, refused with {@link TrafficTokenInvalid} otherwise. It is never
 * shown whole: only {@link #masked()}.
 */
public record TrafficToken(String value) {
   private static final int LEAST_LENGTH = 16;
   private static final int SHOWN_END = 4;
   private static final String HIDDEN = "••••••••";
   private static final String PREFIX = "fdy_";

   public TrafficToken {
      if (value == null || value.length() < LEAST_LENGTH || value.chars().anyMatch(Character::isWhitespace)) {
         throw new TrafficTokenInvalid();
      }
   }

   /**
    * The token as a person may see it: Foundry's prefix {@code fdy_} when it has
    * it, then hidden characters and its last four ({@code fdy_••••••••3f2a});
    * nothing else of it, whatever it holds ({@code ••••••••3f2a}).
    */
   public String masked() {
      return (value.startsWith(PREFIX) ? PREFIX : "") + HIDDEN + value.substring(value.length() - SHOWN_END);
   }

   @Override
   public String toString() {
      return masked();
   }
}
