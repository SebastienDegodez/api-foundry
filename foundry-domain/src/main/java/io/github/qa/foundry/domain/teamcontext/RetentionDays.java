package io.github.qa.foundry.domain.teamcontext;

import java.util.regex.Pattern;

/**
 * How many days a team space keeps the traffic it receives, as its Settings
 * screen proposes it (§11 Données, H3): a whole number of days from 1 to 30, 7
 * when the team sets none. Anything else is refused with
 * {@link RetentionDaysInvalid}, naming the bound it breaks.
 */
public record RetentionDays(long days) {
   private static final long MINIMUM = 1;
   private static final long MAXIMUM = 30;
   private static final long STANDARD = 7;
   private static final Pattern WHOLE_NUMBER = Pattern.compile("-?\\d+");
   private static final int LONGEST = 9;

   public RetentionDays {
      if (days < MINIMUM) {
         throw new RetentionDaysInvalid(String.valueOf(days), RetentionBound.MINIMUM);
      }
      if (days > MAXIMUM) {
         throw new RetentionDaysInvalid(String.valueOf(days), RetentionBound.MAXIMUM);
      }
   }

   /** The retention of a team space that sets none: 7 days. */
   public static RetentionDays standard() {
      return new RetentionDays(STANDARD);
   }

   /**
    * The retention as written or typed ({@code 14}); a text that is not a whole
    * number of days names the whole range.
    */
   public static RetentionDays written(String text) {
      String typed = text.strip();
      if (!WHOLE_NUMBER.matcher(typed).matches()) {
         throw new RetentionDaysInvalid(typed, RetentionBound.RANGE);
      }
      if (typed.replace("-", "").length() > LONGEST) {
         throw new RetentionDaysInvalid(typed, typed.startsWith("-") ? RetentionBound.MINIMUM : RetentionBound.MAXIMUM);
      }
      return new RetentionDays(Long.parseLong(typed));
   }

   /** The fewest days a team space may keep its traffic. */
   public static long minimum() {
      return MINIMUM;
   }

   /** The most days a team space may keep its traffic. */
   public static long maximum() {
      return MAXIMUM;
   }

   /** As {@code config.yaml} writes it: {@code 14}. */
   public String text() {
      return String.valueOf(days);
   }
}
