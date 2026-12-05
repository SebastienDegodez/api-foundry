package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.SequencedMap;
import java.util.stream.Collectors;

/**
 * The OpenAPI 3.1 document consolidated from the calls of one flow without
 * contract (E2.4): each call whose pattern a person confirmed or corrected
 * becomes a call of the operation {@code METHOD pattern}, in the order their
 * first call arrived, at most {@value #OPERATIONS}, the calls of the others
 * counted as left out, as those of a method OpenAPI does not name; a call whose
 * pattern is still proposed is held out, its pattern to confirm (E2.12). The
 * bodies are inferred by {@code schema.inference v1} within one budget. The
 * document names, types and counts, never a value of the traffic (§11 Données):
 * the same calls give the same document.
 */
public final class TrafficConsolidation {
   static final int OPERATIONS = 100;
   static final String VERSION = "3.1.0";

   private final String title;
   private final HiddenParameters hidden;

   public TrafficConsolidation(String title, HiddenParameters hidden) {
      this.title = title;
      this.hidden = hidden;
   }

   public ConsolidatedDocument consolidate(List<PatternedCall> calls) {
      Map<Boolean, List<PatternedCall>> decided = calls.stream()
            .collect(Collectors.partitioningBy(PatternedCall::decided));
      List<PatternToConfirm> toConfirm = grouped(decided.get(false)).values().stream()
            .map(group -> new PatternToConfirm(group.getFirst().operation(), group.size())).toList();
      List<OperationCalls> operations = grouped(decided.get(true)).values().stream().map(
            group -> new OperationCalls(group.getFirst().operation(), group.stream().map(PatternedCall::call).toList()))
            .toList();
      List<OperationCalls> described = operations.stream().filter(operation -> operation.operation().described())
            .limit(OPERATIONS).toList();
      int leftOut = decided.get(true).size() - described.stream().mapToInt(operation -> operation.calls().size()).sum();
      Omissions omissions = new Omissions();
      DocumentBudget budget = new DocumentBudget(omissions);
      List<ConsolidatedOperation> consolidated = described.stream()
            .map(operation -> operation.consolidated(hidden, budget)).toList();
      return new ConsolidatedDocument(document(consolidated),
            new ConsolidationReport(consolidated, new Unread(new PendingCalls(toConfirm, leftOut), omissions)));
   }

   private static SequencedMap<String, List<PatternedCall>> grouped(List<PatternedCall> calls) {
      return calls.stream()
            .collect(Collectors.groupingBy(call -> call.operation().key(), LinkedHashMap::new, Collectors.toList()));
   }

   private DocumentMapping document(List<ConsolidatedOperation> operations) {
      SequencedMap<String, DocumentNode> paths = new LinkedHashMap<>();
      operations.stream()
            .collect(Collectors.groupingBy(operation -> operation.operation().pattern().text(), LinkedHashMap::new,
                  Collectors.toMap(operation -> operation.operation().method().toLowerCase(Locale.ROOT),
                        operation -> (DocumentNode) operation.inference().node(), (first, second) -> first,
                        LinkedHashMap::new)))
            .forEach((path, methods) -> paths.put(path, new DocumentMapping(methods)));
      SequencedMap<String, DocumentNode> document = new LinkedHashMap<>();
      document.put("openapi", Documents.text(VERSION));
      document.put("info", info());
      document.put("paths", new DocumentMapping(paths));
      return new DocumentMapping(document);
   }

   private DocumentMapping info() {
      SequencedMap<String, DocumentNode> info = new LinkedHashMap<>();
      info.put("title", Documents.text(title));
      info.put("version", Documents.text("0.1.0"));
      info.put("description", Documents.text("Consolidated by Foundry from observed traffic ("
            + SchemaInferenceV1.REFERENCE.text() + ", " + PathNamingV2.REFERENCE.text() + ")."));
      return new DocumentMapping(info);
   }
}
