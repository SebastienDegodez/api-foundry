package io.github.qa.foundry.infrastructure.gherkin;

import io.cucumber.gherkin.GherkinParser;
import io.cucumber.messages.types.Envelope;
import io.cucumber.messages.types.Examples;
import io.cucumber.messages.types.Feature;
import io.cucumber.messages.types.FeatureChild;
import io.cucumber.messages.types.GherkinDocument;
import io.cucumber.messages.types.RuleChild;
import io.cucumber.messages.types.Source;
import io.cucumber.messages.types.SourceMediaType;
import io.cucumber.messages.types.Step;
import io.cucumber.messages.types.TableCell;
import io.cucumber.messages.types.TableRow;
import io.cucumber.messages.types.Tag;
import io.github.qa.foundry.application.design.port.ScenarioReader;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.Scenario;
import io.github.qa.foundry.domain.design.ScenarioRows;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;
import java.util.stream.IntStream;
import java.util.stream.Stream;

/**
 * Reads the scenarios of a feature document with {@code io.cucumber:gherkin}
 * (PRD §18). Anti-Corruption Layer: names, tags (the feature's and the
 * scenario's), step texts and {@code Examples} rows become Test design's
 * {@link Scenario} values; no Cucumber message type leaves it. The document is
 * only read. A document Gherkin cannot parse holds no scenario.
 */
public final class CucumberScenarioReader implements ScenarioReader {
   private final GherkinParser parser = GherkinParser.builder().includeSource(false).includePickles(false).build();

   @Override
   public List<Scenario> read(FeatureDocument feature) {
      Envelope source = Envelope
            .of(new Source(feature.path(), feature.content(), SourceMediaType.TEXT_X_CUCUMBER_GHERKIN_PLAIN));
      return parser.parse(source).flatMap(envelope -> envelope.getGherkinDocument().stream())
            .flatMap(document -> scenarios(feature.path(), document)).toList();
   }

   private static Stream<Scenario> scenarios(String path, GherkinDocument document) {
      return document.getFeature().stream().flatMap(feature -> feature.getChildren().stream()
            .flatMap(CucumberScenarioReader::scenarios).map(scenario -> scenario(path, feature, scenario)));
   }

   private static Stream<io.cucumber.messages.types.Scenario> scenarios(FeatureChild child) {
      return Stream.concat(child.getScenario().stream(), child.getRule().stream()
            .flatMap(rule -> rule.getChildren().stream()).flatMap(CucumberScenarioReader::scenario));
   }

   private static Stream<io.cucumber.messages.types.Scenario> scenario(RuleChild child) {
      return child.getScenario().stream();
   }

   private static Scenario scenario(String path, Feature feature, io.cucumber.messages.types.Scenario scenario) {
      List<String> tags = Stream.concat(scenario.getTags().stream(), feature.getTags().stream()).map(Tag::getName)
            .toList();
      return Scenario.of(path, scenario.getName(), tags, scenario.getSteps().stream().map(Step::getText).toList(),
            new ScenarioRows(scenario.getExamples().stream().flatMap(CucumberScenarioReader::rows).toList()));
   }

   private static Stream<SequencedMap<String, String>> rows(Examples examples) {
      List<String> columns = examples.getTableHeader().map(CucumberScenarioReader::cells).orElse(List.of());
      return examples.getTableBody().stream().map(CucumberScenarioReader::cells).map(cells -> {
         SequencedMap<String, String> row = new LinkedHashMap<>();
         IntStream.range(0, Math.min(columns.size(), cells.size()))
               .forEach(index -> row.put(columns.get(index), cells.get(index)));
         return row;
      });
   }

   private static List<String> cells(TableRow row) {
      return row.getCells().stream().map(TableCell::getValue).toList();
   }
}
