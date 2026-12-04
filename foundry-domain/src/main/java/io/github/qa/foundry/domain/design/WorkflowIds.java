package io.github.qa.foundry.domain.design;

import java.util.HashSet;
import java.util.Locale;
import java.util.Set;
import java.util.stream.IntStream;

/**
 * The ids already taken by the workflows of one request, and the next one free
 * for a name: in ASCII, lower case, at most {@value #LONGEST_ID} characters
 * with its rank, {@code -2}, {@code -3}… when taken (E3.3). The ids that start
 * with {@value #TRAFFIC} are the journeys' alone: a scenario's or a lifecycle's
 * name that would start so starts with {@code traffic_}, so that no two
 * workflows, built from traffic or not, ever share a file.
 */
final class WorkflowIds {
   static final int LONGEST_ID = 64;
   static final String TRAFFIC = "traffic-";
   private static final String OUTSIDE_TRAFFIC = "traffic_";

   private final Set<String> taken;
   private final String unnamed;

   WorkflowIds(Set<String> taken, String unnamed) {
      this.taken = new HashSet<>(taken);
      this.unnamed = unnamed;
   }

   /** The id of a scenario's or a lifecycle's workflow, never a journey's. */
   WorkflowId next(String name) {
      String base = ascii(name);
      return free(base.startsWith(TRAFFIC) ? OUTSIDE_TRAFFIC + base.substring(TRAFFIC.length()) : base);
   }

   /** The id of a journey's workflow: {@value #TRAFFIC} and its name. */
   WorkflowId journey(String name) {
      return free(TRAFFIC + ascii(name));
   }

   private static String ascii(String name) {
      return name.toLowerCase(Locale.ROOT).replaceAll("[^a-z0-9_]+", "-").replaceAll("^-+|-+$", "");
   }

   /**
    * The first id free for this base, the base cut before its rank so that the id
    * keeps both within {@value #LONGEST_ID} characters.
    */
   private WorkflowId free(String ascii) {
      String base = ascii.isEmpty() || ascii.equals(TRAFFIC) ? ascii + unnamed : ascii;
      String id = IntStream.iterate(1, rank -> rank + 1).mapToObj(rank -> rank == 1 ? "" : "-" + rank)
            .map(rank -> cut(base, LONGEST_ID - rank.length()) + rank).filter(candidate -> !taken.contains(candidate))
            .findFirst().orElseThrow();
      taken.add(id);
      return new WorkflowId(id);
   }

   private static String cut(String base, int longest) {
      return base.substring(0, Math.min(longest, base.length())).replaceAll("-+$", "");
   }
}
