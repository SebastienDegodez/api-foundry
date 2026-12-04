package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.domain.shared.AiProvider;
import java.util.Comparator;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.stream.Collectors;

/**
 * Handles {@link ListAiUsage}: the journal of each team space read apart, the
 * calls since the query's time counted by provider, in the order of their first
 * call, and the {@value #LATEST} latest listed, newest first (§11 Audit, §11
 * Isolation).
 */
public final class ListAiUsageHandler {
   static final int LATEST = 50;

   private final AiUsageJournal journal;

   public ListAiUsageHandler(AiUsageJournal journal) {
      this.journal = journal;
   }

   public AiUsage handle(ListAiUsage query) {
      List<AiCallEntry> calls = journal.teamSpaces().stream().flatMap(space -> journal.calls(space).stream())
            .filter(entry -> !entry.at().isBefore(query.since()))
            .sorted(Comparator.comparing(AiCallEntry::at).reversed()).toList();
      Map<AiProvider, Long> perProvider = calls.reversed().stream().collect(
            Collectors.groupingBy(entry -> entry.call().provider(), LinkedHashMap::new, Collectors.counting()));
      return new AiUsage(
            perProvider.entrySet().stream().map(count -> new ProviderCalls(count.getKey(), count.getValue())).toList(),
            calls.stream().limit(LATEST).toList());
   }
}
