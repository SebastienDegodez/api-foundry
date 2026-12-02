package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.math.BigDecimal;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The examples scenarios produce (story #18, E1.3): one per Examples row, rank
 * 2 of PRD §9 under the contract, a row outside the contract noted
 * {@code OutsideContract} and never written.
 */
class ScenarioExampleDesignerTest {
   private static final String FEATURE = "features/pastry.feature";
   private static final OperationKey ORDER = new OperationKey("POST /orders");
   private static final OperationKey READ = new OperationKey("GET /pastry/{name}");
   private static final OperationKey CANCEL = new OperationKey("DELETE /orders/{id}");
   private static final ValueResolution RESOLUTION = ValueResolution.of(new Seed("4211"), ExamplesMode.COMPLETE,
         ValueLanguage.FR, new SeededDrawSource());
   private static final ScenarioExampleDesigner DESIGNER = new ScenarioExampleDesigner();

   @Test
   void eachRowGivesOneGherkinExampleNamedAfterTheScenarioAndTheRow() {
      Scenario outline = outline("Commander une pâtisserie", row("Millefeuille", "L"), row("Eclair", "M"));

      List<Example> examples = design(link(outline, ORDER, LinkOrigin.REFERENCE, Map.of()));

      assertEquals(List.of("commander-une-patisserie-1", "commander-une-patisserie-2"),
            examples.stream().map(Example::name).toList());
      assertEquals(List.of(Technique.GHERKIN, Technique.GHERKIN), examples.stream().map(Example::technique).toList());
      assertEquals(Optional.of(new ScenarioTrace(outline.reference(), LinkOrigin.REFERENCE)),
            examples.getFirst().scenario());
      assertEquals(
            new ValueTrace(new ValuePath("request.body.name"), new ExampleValue("\"Eclair\""),
                  new ValueOrigin(ValueRank.GHERKIN, "gherkin features/pastry.feature#commander-une-patisserie")),
            trace(examples.get(1), "request.body.name"));
      assertTrue(examples.stream().allMatch(Example::isValid));
   }

   @Test
   void aScenarioWithoutTableGivesOneExampleNamedAfterIt() {
      Scenario plain = Scenario.of(FEATURE, "Commander un éclair", List.of(), List.of(), ScenarioRows.none());

      List<Example> examples = design(link(plain, ORDER, LinkOrigin.PATTERN, Map.of("name", "Eclair", "size", "M")));

      assertEquals(List.of("commander-un-eclair"), examples.stream().map(Example::name).toList());
      assertEquals(new ExampleValue("\"M\""), trace(examples.getFirst(), "request.body.size").value());
   }

   @Test
   void aParameterWrittenAsAColumnTakesThatColumnOfTheRow() {
      Scenario outline = outline("Commander", row("Eclair", "M"));

      Example example = design(link(outline, ORDER, LinkOrigin.PATTERN,
            Map.of("name", "<name>", "size", "<taille>", "quantity", "<quantity"))).getFirst();

      assertEquals(new ExampleValue("\"Eclair\""), trace(example, "request.body.name").value());
      assertEquals(new ExampleValue("\"<taille>\""), trace(example, "request.body.size").value());
      assertEquals(new ExampleValue("\"<quantity\""), trace(example, "request.body.quantity").value());
   }

   @Test
   void aRowOutsideTheContractIsNotedOnEachRejectedValueAndNeverWritten() {
      Scenario outline = outline("Commander", row("Millefeuille", "L"), row("Paris-Brest", "XL"));
      ExampleSet set = DESIGNER.design(contract(),
            new ScenarioCoverage(List.of(link(outline, ORDER, LinkOrigin.TAG, Map.of())), List.of(), List.of()),
            RESOLUTION);

      Example invalid = set.stream().toList().get(1);

      assertFalse(invalid.isValid());
      assertEquals(List.of(new ValueNote(new ValuePath("request.body.size"), "OutsideContract")),
            invalid.values().notes());
      assertEquals(List.of("commander-1"), set.valid().stream().map(Example::name).toList());
   }

   @Test
   void aRejectedParameterIsNotedOnItsPath() {
      Scenario outline = Scenario.of(FEATURE, "Consulter", List.of(), List.of(),
            new ScenarioRows(List.of(cells(Map.of("name", "x", "ignored", "y")))));

      Example example = design(link(outline, READ, LinkOrigin.TAG, Map.of())).getFirst();

      assertEquals(List.of(new ValueNote(new ValuePath("request.parameters.name"), "OutsideContract")),
            example.values().notes());
   }

   @Test
   void theContractStillWinsOverTheRow() {
      Scenario outline = outline("Commander", row("Eclair", "M"));

      Example example = design(link(outline, ORDER, LinkOrigin.TAG, Map.of())).getFirst();

      assertEquals(
            new ValueTrace(new ValuePath("request.body.note"), new ExampleValue("\"merci\""), ValueOrigin.contract()),
            trace(example, "request.body.note"));
   }

   @Test
   void anOperationTheContractLacksOrWithoutSuccessResponseGivesNoExample() {
      Scenario plain = Scenario.of(FEATURE, "Annuler", List.of(), List.of(), ScenarioRows.none());

      assertEquals(List.of(), design(link(plain, CANCEL, LinkOrigin.TAG, Map.of())));
      assertEquals(List.of(),
            DESIGNER.design(
                  contract(new ContractOperation(ORDER,
                        new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.empty()),
                              new ResponseSpecs(List.of(new ResponseSpec("400", Optional.empty())))))),
                  new ScenarioCoverage(List.of(link(plain, ORDER, LinkOrigin.TAG, Map.of())), List.of(), List.of()),
                  RESOLUTION).stream().toList());
   }

   @Test
   void twoScenariosOfTheSameNameGiveTwoExamplesOfDistinctNames() {
      Scenario first = Scenario.of(FEATURE, "Commander", List.of(), List.of(), ScenarioRows.none());
      Scenario second = Scenario.of("features/order-flow.feature", "Commander", List.of(), List.of(),
            ScenarioRows.none());
      Scenario outline = outline("Commander", row("Eclair", "M"), row("Chou", "S"));
      Scenario numbered = Scenario.of(FEATURE, "Commander 1", List.of(), List.of(), ScenarioRows.none());
      Scenario third = Scenario.of("features/delivery.feature", "Commander", List.of(), List.of(), ScenarioRows.none());

      List<Example> examples = DESIGNER.design(contract(),
            new ScenarioCoverage(
                  List.of(link(first, ORDER, LinkOrigin.TAG, Map.of()), link(second, ORDER, LinkOrigin.TAG, Map.of()),
                        link(first, READ, LinkOrigin.TAG, Map.of()), link(outline, ORDER, LinkOrigin.TAG, Map.of()),
                        link(numbered, ORDER, LinkOrigin.TAG, Map.of()), link(third, ORDER, LinkOrigin.TAG, Map.of())),
                  List.of(), List.of()),
            RESOLUTION).stream().toList();

      assertEquals(
            List.of("POST /orders commander", "POST /orders commander-2", "GET /pastry/{name} commander",
                  "POST /orders commander-1", "POST /orders commander-2-2", "POST /orders commander-1-2",
                  "POST /orders commander-3"),
            examples.stream().map(example -> example.operation().value() + " " + example.name()).toList());
   }

   @Test
   void aColumnNamesItsFieldByNormalizedNameForTheValueAndForTheContractCheck() {
      SequencedMap<String, String> cells = new LinkedHashMap<>();
      cells.put("Size", "XL");
      cells.put("si_ze", "S");
      Scenario outline = Scenario.of(FEATURE, "Commander", List.of(), List.of(), new ScenarioRows(List.of(cells)));

      Example example = design(link(outline, ORDER, LinkOrigin.TAG, Map.of())).getFirst();

      assertEquals(new ExampleValue("\"XL\""), trace(example, "request.body.size").value());
      assertEquals(List.of(new ValueNote(new ValuePath("request.body.size"), "OutsideContract")),
            example.values().notes());
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"string|Eclair|\"Eclair\"", "integer|3|3", "integer|trois|\"trois\"",
         "number|4.40|4.40", "boolean|true|true", "boolean|false|false", "boolean|oui|\"oui\"", "string|3|\"3\"",
         "integer|+5|5", "integer|05|5", "number|.5|0.5", "number|5.|5", "integer|' 7 '|7", "number|1e3|1E+3"})
   void aCellIsWrittenAsTheJsonItsSchemaAsks(String type, String text, String json) {
      assertEquals(new ExampleValue(json), ScenarioCell.json(scalar(type), text));
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"integer|3|true", "integer|3.0|true", "integer|3.5|false",
         "integer|trois|false", "integer|0|false", "integer|1|true", "integer|10|true", "integer|11|false",
         "number|0|false", "number|0.01|true", "number|9.99|true", "number|10|false", "boolean|true|true",
         "boolean|false|true", "boolean|oui|false", "string|anything|true"})
   void aCellIsAcceptedWithinItsTypeAndRange(String type, String text, boolean accepted) {
      NumericRange range = "integer".equals(type)
            ? new NumericRange(Optional.of(NumericBound.inclusive(BigDecimal.ONE)),
                  Optional.of(NumericBound.inclusive(BigDecimal.TEN)), Optional.empty())
            : new NumericRange(Optional.of(new NumericBound(BigDecimal.ZERO, true)),
                  Optional.of(new NumericBound(BigDecimal.TEN, true)), Optional.empty());
      SchemaSpec schema = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of(type), SchemaMembers.none()),
            new SchemaConstraints(range, Optional.empty()));

      assertEquals(accepted, ScenarioCell.accepted(schema, text));
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"S|true", "XL|false", "M|true"})
   void aCellIsAcceptedWhenTheContractEnumeratesIt(String size, boolean accepted) {
      SchemaSpec schema = new SchemaSpec(
            new DeclaredValues(Optional.empty(),
                  new EnumeratedValues(List.of(new ExampleValue("\"S\""), new ExampleValue("\"M\"")))),
            new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()));

      assertEquals(accepted, ScenarioCell.accepted(schema, size));
   }

   @ParameterizedTest
   @CsvSource(delimiter = ';', value = {"^(S|M|L)$;M;true", "^(S|M|L)$;XL;false", "^[A-Z;anything;true"})
   void aCellIsAcceptedWhenItMatchesThePatternAndAnUnreadablePatternJudgesNothing(String pattern, String text,
         boolean accepted) {
      SchemaSpec schema = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()),
            new SchemaConstraints(NumericRange.none(), Optional.of(pattern)));

      assertEquals(accepted, ScenarioCell.accepted(schema, text));
   }

   @Test
   void theGherkinSourceGivesNoValueToAnObjectAnArrayOrAnUnnamedField() {
      GherkinValues values = new GherkinValues(ScenarioReference.of(FEATURE, "Commander"),
            cells(Map.of("customer", "Claire", "lines", "3", "Postal_Code", "75011")));

      assertEquals(ValueRank.GHERKIN, values.rank());
      assertEquals(Optional.empty(), values.valueOf(field("customer", SchemaType.of("object"))));
      assertEquals(Optional.empty(), values.valueOf(field("lines", SchemaType.of("array"))));
      assertEquals(Optional.empty(), values.valueOf(field("price", SchemaType.of("number"))));
      assertEquals(Optional.of(new ExampleValue("\"75011\"")),
            values.valueOf(field("postalCode", SchemaType.of("string"))).map(ResolvedValue::value));
   }

   @Test
   void aFeatureDocumentHasAPathAndAContent() {
      assertThrows(IllegalArgumentException.class, () -> new FeatureDocument(" ", "Feature: x"));
      assertThrows(IllegalArgumentException.class, () -> new FeatureDocument(null, "Feature: x"));
      assertThrows(IllegalArgumentException.class, () -> new FeatureDocument(FEATURE, ""));
      assertThrows(IllegalArgumentException.class, () -> new FeatureDocument(FEATURE, null));
      assertEquals(FEATURE, new FeatureDocument(FEATURE, "Feature: x").path());
   }

   @Test
   void rowsAreCopiedAndCannotChange() {
      SequencedMap<String, String> cells = row("Eclair", "M");
      ScenarioRows rows = new ScenarioRows(List.of(cells));
      cells.put("size", "XL");

      assertEquals(List.of(row("Eclair", "M")), rows.rows());
      assertThrows(UnsupportedOperationException.class, () -> rows.rows().getFirst().put("size", "S"));
   }

   @Test
   void anExampleIsValidUnlessAValueIsOutsideTheContract() {
      ExampleExchange exchange = new ExampleExchange(
            new ExampleRequest(new ExampleParameters(new LinkedHashMap<>()), Optional.empty()),
            new ExampleResponse("200", Optional.empty()));
      ValuePath body = new ValuePath("response.body");

      assertTrue(new Example(new ExampleKey(ORDER, new ExampleName("nominal")), ExampleLabel.of(Technique.NOMINAL),
            exchange, new ValueTraces(List.of(), List.of(new ValueNote(body, "NoRequiredField")))).isValid());
      assertFalse(
            new Example(new ExampleKey(ORDER, new ExampleName("x")),
                  ExampleLabel.of(new ScenarioTrace(new ScenarioReference(FEATURE, "x"), LinkOrigin.TAG)), exchange,
                  new ValueTraces(List.of(),
                        List.of(new ValueNote(body, "NoRequiredField"), new ValueNote(body, "OutsideContract"))))
                  .isValid());
   }

   private static List<Example> design(ScenarioLink link) {
      return DESIGNER.design(contract(), new ScenarioCoverage(List.of(link), List.of(), List.of()), RESOLUTION).stream()
            .toList();
   }

   private static ScenarioLink link(Scenario scenario, OperationKey operation, LinkOrigin origin,
         Map<String, String> captured) {
      return new ScenarioLink(scenario, operation, origin, new LinkedHashMap<>(captured));
   }

   private static Scenario outline(String name, SequencedMap<String, String>... rows) {
      return Scenario.of(FEATURE, name, List.of(), List.of(), new ScenarioRows(List.of(rows)));
   }

   private static SequencedMap<String, String> row(String name, String size) {
      SequencedMap<String, String> row = new LinkedHashMap<>();
      row.put("name", name);
      row.put("size", size);
      return row;
   }

   private static SequencedMap<String, String> cells(Map<String, String> cells) {
      return new LinkedHashMap<>(cells);
   }

   private static ValueTrace trace(Example example, String path) {
      return example.values().values().stream().filter(trace -> trace.path().text().equals(path)).findFirst()
            .orElseThrow(() -> new AssertionError(path + " : " + example.values()));
   }

   private static ValueField field(String name, SchemaType type) {
      return new ValueField(ORDER, ValuePath.requestBody().property(name), name,
            new SchemaSpec(DeclaredValues.none(), new SchemaStructure(type, SchemaMembers.none())), Optional.empty());
   }

   private static SchemaSpec scalar(String type) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of(type), SchemaMembers.none()));
   }

   /**
    * Reading a pastry by a name that follows {@code ^[A-Z]}, ordering one whose
    * size follows {@code ^(S|M|L)$} and whose note declares {@code merci}.
    */
   private static RestContract contract() {
      SequencedMap<String, SchemaSpec> fields = new LinkedHashMap<>();
      fields.put("name", scalar("string"));
      fields.put("size",
            new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()),
                  new SchemaConstraints(NumericRange.none(), Optional.of("^(S|M|L)$"))));
      fields.put("quantity", scalar("string"));
      fields.put("note",
            new SchemaSpec(new DeclaredValues(Optional.of(new ExampleValue("\"merci\"")), EnumeratedValues.none()),
                  new SchemaStructure(SchemaType.of("string"), SchemaMembers.none())));
      SchemaSpec order = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("object"), new SchemaMembers(new Properties(fields), Optional.empty())));
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("name",
            new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()),
                  new SchemaConstraints(NumericRange.none(), Optional.of("^[A-Z]"))));
      ResponseSpecs created = new ResponseSpecs(List.of(new ResponseSpec("201", Optional.empty())));
      return contract(
            new ContractOperation(READ,
                  new OperationSpec(new RequestSpec(new ParameterSpecs(parameters), Optional.empty()), created)),
            new ContractOperation(ORDER,
                  new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.of(order)), created)));
   }

   private static RestContract contract(ContractOperation... operations) {
      return new RestContract(ApiIdentity.of("Pastry Orders", "1.0"),
            new ContractPaths(new ContractOperations(List.of(operations)), new UnresolvedReferences(List.of())));
   }
}
