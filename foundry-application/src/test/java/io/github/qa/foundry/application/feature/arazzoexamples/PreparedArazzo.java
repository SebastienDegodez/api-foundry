package io.github.qa.foundry.application.feature.arazzoexamples;

import io.github.qa.foundry.application.design.port.ArazzoReader;
import io.github.qa.foundry.domain.design.ArazzoDocument;
import io.github.qa.foundry.domain.design.WrittenCall;
import io.github.qa.foundry.domain.design.WrittenExchange;
import io.github.qa.foundry.domain.design.WrittenOperation;
import io.github.qa.foundry.domain.design.WrittenResults;
import io.github.qa.foundry.domain.design.WrittenStep;
import io.github.qa.foundry.domain.design.WrittenWorkflow;
import io.github.qa.foundry.domain.design.WrittenWorkflows;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Double of the {@code ArazzoReader} gateway: answers the workflow the scenario
 * describes as a table, whatever document is read. The bounded Jackson reading
 * of a real document after the {@code arazzo-1.1} check is proven by the
 * foundry-infrastructure tests and the foundry-app ones.
 */
final class PreparedArazzo implements ArazzoReader {
   private String file = "";
   private WrittenWorkflows workflows = new WrittenWorkflows(List.of());

   void describe(String name, String workflowId, List<Map<String, String>> rows) {
      file = name;
      List<WrittenStep> steps = new ArrayList<>();
      rows.forEach(row -> steps.add(new WrittenStep(row.get("étape"), new WrittenCall(
            new WrittenOperation(Optional.of(row.get("opération")), Optional.empty()),
            new WrittenExchange(pairs(row.get("paramètres")), new WrittenResults(pairs(row.get("sorties")),
                  Optional.ofNullable(row.get("critères")).filter(text -> !text.isBlank()).stream().toList()))))));
      workflows = new WrittenWorkflows(List.of(new WrittenWorkflow(workflowId, steps)));
   }

   String file() {
      return file;
   }

   @Override
   public WrittenWorkflows read(ArazzoDocument document) {
      return workflows;
   }

   /** {@code orderId=$response.body#/id}, several separated by {@code ;}. */
   private static SequencedMap<String, String> pairs(String written) {
      SequencedMap<String, String> pairs = new LinkedHashMap<>();
      Arrays.stream(Optional.ofNullable(written).orElse("").split(";")).map(String::strip)
            .filter(pair -> !pair.isEmpty()).map(pair -> pair.split("=", 2))
            .forEach(pair -> pairs.put(pair[0], pair[1]));
      return pairs;
   }
}
