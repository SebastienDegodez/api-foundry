package io.github.qa.foundry.infrastructure.gherkin;

import io.cucumber.gherkin.GherkinParser;
import io.cucumber.messages.types.Background;
import io.cucumber.messages.types.Envelope;
import io.cucumber.messages.types.Examples;
import io.cucumber.messages.types.FeatureChild;
import io.cucumber.messages.types.GherkinDocument;
import io.cucumber.messages.types.Rule;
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
import io.github.qa.foundry.domain.design.ScenarioSteps;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;
import java.util.stream.IntStream;
import java.util.stream.Stream;

/**
 * Reads the scenarios of a feature document with {@code io.cucumber:gherkin}
 * (PRD §18). Anti-Corruption Layer: names, tags (the scenario's, then its
 * rule's, then the feature's, as Gherkin inherits them), step texts (its own,
 * and apart the feature's, then the rule's, {@code Background} steps) and
 * {@code Examples} rows become Test design's {@link Scenario} values; no
 * Cucumber message type leaves it. The document is only read. A document
 * Gherkin cannot parse holds no scenario.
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
            .flatMap(child -> scenarios(path, child, new Inherited(feature.getTags(), background(
                  feature.getChildren().stream().flatMap(featureChild -> featureChild.getBackground().stream()))))));
   }

   /**
    * What a scenario inherits from its rule and its feature: their tags, and the
    * steps of their {@code Background}, the feature's first.
    */
   private record Inherited(List<Tag> tags, List<String> steps) {
      Inherited within(Rule rule) {
         return new Inherited(Stream.concat(rule.getTags().stream(), tags.stream()).toList(),
               Stream.concat(steps.stream(),
                     background(rule.getChildren().stream().flatMap(ruleChild -> ruleChild.getBackground().stream()))
                           .stream())
                     .toList());
      }
   }

   private static List<String> background(Stream<Background> backgrounds) {
      return backgrounds.flatMap(background -> background.getSteps().stream()).map(Step::getText).toList();
   }

   /**
    * The scenarios of a feature child: its own, or those of its rule, which
    * inherit the rule's tags, then the feature's, and keep the feature's
    * background steps, then the rule's, apart from their own.
    */
   private static Stream<Scenario> scenarios(String path, FeatureChild child, Inherited feature) {
      Stream<Scenario> own = child.getScenario().stream().map(scenario -> scenario(path, scenario, feature));
      Stream<Scenario> ruled = child.getRule().stream()
            .flatMap(rule -> rule.getChildren().stream().flatMap(ruleChild -> ruleChild.getScenario().stream())
                  .map(scenario -> scenario(path, scenario, feature.within(rule))));
      return Stream.concat(own, ruled);
   }

   private static Scenario scenario(String path, io.cucumber.messages.types.Scenario scenario, Inherited inherited) {
      List<String> tags = Stream.concat(scenario.getTags().stream(), inherited.tags().stream()).map(Tag::getName)
            .toList();
      ScenarioSteps steps = new ScenarioSteps(inherited.steps(),
            scenario.getSteps().stream().map(Step::getText).toList());
      return Scenario.of(path, scenario.getName(), tags, steps,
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
