package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.PriorityQueue;

/**
 * Handles {@link ListAiUsage}: the journal of each team space read apart, one
 * call at a time, and only its calls since the query's time; they are counted
 * by provider, in the order of each provider's first call, and only the
 * {@value #LATEST} latest are held, listed newest first (§11 Audit, §11
 * Isolation). Whatever the journals hold, the reading keeps no more than these
 * counts and these calls. A journal that cannot be read whole is named
 * unreadable and none of its calls counts; the others are still read. Journals
 * that cannot be listed give no usage, said so, never an error.
 */
public final class ListAiUsageHandler {
   static final int LATEST = 50;
   private static final Comparator<AiCallEntry> OLDEST_FIRST = Comparator.comparing(AiCallEntry::at);

   private final AiUsageJournal journal;

   public ListAiUsageHandler(AiUsageJournal journal) {
      this.journal = journal;
   }

   public AiUsage handle(ListAiUsage query) {
      List<TeamSpaceId> spaces;
      try {
         spaces = journal.teamSpaces();
      } catch (RuntimeException unlisted) {
         return AiUsage.unlisted();
      }
      Tally tally = new Tally();
      List<TeamSpaceId> unreadable = new ArrayList<>();
      for (TeamSpaceId space : spaces) {
         Tally read = new Tally();
         if (whole(space, query, read)) {
            tally.add(read);
         } else {
            unreadable.add(space);
         }
      }
      return new AiUsage(tally.providers(), tally.latest(), unreadable);
   }

   /** Whether the space's journal was read whole into this tally. */
   private boolean whole(TeamSpaceId space, ListAiUsage query, Tally read) {
      try {
         return journal.read(space, query.since(), read::count);
      } catch (RuntimeException unread) {
         return false;
      }
   }

   /** The calls read so far: a count and a first call per provider, the latest. */
   private static final class Tally {
      private final Map<AiProvider, Count> counts = new HashMap<>();
      private final PriorityQueue<AiCallEntry> latest = new PriorityQueue<>(LATEST + 1, OLDEST_FIRST);

      void count(AiCallEntry entry) {
         counts.computeIfAbsent(entry.call().provider(), provider -> new Count(entry.at())).add(entry.at());
         keep(entry);
      }

      /** The calls of another tally, a journal read whole, counted here too. */
      void add(Tally read) {
         read.counts.forEach((provider, count) -> counts.merge(provider, count, Count::plus));
         read.latest.forEach(this::keep);
      }

      private void keep(AiCallEntry entry) {
         latest.add(entry);
         if (latest.size() > LATEST) {
            latest.poll();
         }
      }

      List<ProviderCalls> providers() {
         return counts.entrySet().stream()
               .sorted(Comparator.comparing((Map.Entry<AiProvider, Count> count) -> count.getValue().first)
                     .thenComparing(count -> count.getKey().identifier()))
               .map(count -> new ProviderCalls(count.getKey(), count.getValue().calls)).toList();
      }

      List<AiCallEntry> latest() {
         return latest.stream().sorted(OLDEST_FIRST.reversed()).toList();
      }
   }

   /** The calls of one provider and the time of its first. */
   private static final class Count {
      private Instant first;
      private long calls;

      Count(Instant first) {
         this.first = first;
      }

      private Count(Instant first, long calls) {
         this.first = first;
         this.calls = calls;
      }

      Count plus(Count other) {
         return new Count(other.first.isBefore(first) ? other.first : first, calls + other.calls);
      }

      void add(Instant at) {
         calls++;
         if (at.isBefore(first)) {
            first = at;
         }
      }
   }
}
