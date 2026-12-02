package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.IntStream;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.Stream;

/**
 * Designs the examples the linked scenarios produce (E1.3): one per row of
 * their {@code Examples} tables, one for a scenario without table, technique
 * {@code gherkin}, named after the scenario (and the row number for an
 * outline). Each example follows the value resolution with the row and the step
 * pattern's parameters added at rank 2 (PRD §9); a row value the request schema
 * rejects is noted {@code OutsideContract}. Pure and deterministic.
 */
public final class ScenarioExampleDesigner {
   private static final Pattern PLACEHOLDER = Pattern.compile("<([^<>]+)>");

   public ExampleSet design(RestContract contract, ScenarioCoverage coverage, ValueResolution resolution) {
      return new ExampleSet(coverage.links().stream().flatMap(link -> contract.operation(link.operation()).stream()
            .flatMap(operation -> examples(operation, link, resolution))).toList());
   }

   private static Stream<Example> examples(ContractOperation operation, ScenarioLink link, ValueResolution resolution) {
      String name = link.scenario().reference().name();
      List<SequencedMap<String, String>> rows = link.scenario().rows().rows();
      if (rows.isEmpty()) {
         return operation.scenarioExample(name, link.trace(), values(new LinkedHashMap<>(), link), resolution).stream();
      }
      return IntStream.range(0, rows.size()).boxed()
            .flatMap(index -> operation
                  .scenarioExample(name + "-" + (index + 1), link.trace(), values(rows.get(index), link), resolution)
                  .stream());
   }

   /**
    * The row's cells, then the pattern's parameters; a parameter written
    * {@code <column>} takes that column of the row.
    */
   private static SequencedMap<String, String> values(SequencedMap<String, String> row, ScenarioLink link) {
      SequencedMap<String, String> values = new LinkedHashMap<>(row);
      link.captured().forEach((name, text) -> values.put(name, cell(row, text)));
      return values;
   }

   private static String cell(SequencedMap<String, String> row, String text) {
      Matcher placeholder = PLACEHOLDER.matcher(text);
      return Optional.of(placeholder).filter(Matcher::matches).map(matched -> row.getOrDefault(matched.group(1), text))
            .orElse(text);
   }
}
