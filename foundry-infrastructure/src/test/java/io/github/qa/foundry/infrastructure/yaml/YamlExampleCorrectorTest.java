package io.github.qa.foundry.infrastructure.yaml;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertSame;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.proposal.CorrectedPathNotWritable;
import io.github.qa.foundry.domain.proposal.Correction;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

/** A correction lands in the example of its item, nowhere else (E5.1). */
class YamlExampleCorrectorTest {
   private static final String PATH = "examples/api-pastry-2.0.examples.yaml";
   private static final String PROPOSED = """
         apiVersion: mocks.microcks.io/v1alpha1
         kind: APIExamples
         metadata:
           name: API Pastry
           version: "2.0"
         operations:
           GET /pastry:
             nominal:
               response:
                 status: "200"
                 body:
                 - name: Millefeuille
                   price: 4.4
           PATCH /pastry/{name}:
             boundary.values price 0.01:
               request:
                 parameters:
                   name: Millefeuille
                 body:
                   price: 0.01
               response:
                 status: "200"
             nominal:
               request:
                 body:
                   price: 0.01
         """;

   private final YamlExampleCorrector corrector = new YamlExampleCorrector();

   @Test
   void theValueAtThePathOfTheItemsExampleChangesAndNoOtherExampleDoes() {
      String corrected = correct("PATCH /pastry/{name}", "boundary.values price 0.01",
            new Correction("request.body.price", "0.10"));

      assertEquals(PROPOSED.replaceFirst("price: 0.01", "price: 0.10"), corrected);
   }

   @Test
   void aValueInAListAndATextValueAreCorrectedToo() {
      String corrected = correct("GET /pastry", "nominal", new Correction("response.body[0].name", "\"Eclair\""));
      String asText = correct("PATCH /pastry/{name}", "boundary.values price 0.01",
            new Correction("request.parameters.name", "Paris Brest"));

      assertEquals(PROPOSED.replace("- name: Millefeuille", "- name: Eclair"), corrected);
      assertEquals(PROPOSED.replace("          name: Millefeuille", "          name: Paris Brest"), asText);
   }

   @ParameterizedTest(name = "{0} is written as the text {1}")
   @CsvSource(delimiter = '|', value = {"12 monkeys|12 monkeys", "0.10 0.20|0.10 0.20", "{} x|\"{} x\""})
   void aValueThatIsNotWhollyJsonIsWrittenAsText(String value, String written) {
      String corrected = correct("PATCH /pastry/{name}", "boundary.values price 0.01",
            new Correction("request.body.price", value));

      assertEquals(PROPOSED.replaceFirst("price: 0.01", "price: " + written), corrected);
   }

   @ParameterizedTest(name = "{0}")
   @ValueSource(strings = {"request.body.price.amount", "response.body[1].name", "response.body[0][0]",
         "response.body.name", "request.body[0]"})
   void aPathTheExampleCannotFollowIsRefused(String path) {
      CorrectedPathNotWritable refused = assertThrows(CorrectedPathNotWritable.class,
            () -> correct(path.startsWith("request") ? "PATCH /pastry/{name}" : "GET /pastry",
                  path.startsWith("request") ? "boundary.values price 0.01" : "nominal", new Correction(path, "1")));

      assertEquals(path, refused.path());
   }

   @Test
   void aFileThatDoesNotHoldTheItemIsDeliveredAsProposed() {
      ProposedFile other = new ProposedFile("examples/other.examples.yaml", "kind: APIExamples\n# comment\n");

      ProposedFiles files = corrector.corrected(new ProposedFiles(List.of(other)),
            new ReviewItemKey(new OperationKey("PATCH /pastry/{name}"), new ItemName("nominal")),
            new Correction("request.body.price", "0.10"));

      assertSame(other, files.stream().findFirst().orElseThrow());
   }

   private String correct(String operation, String item, Correction correction) {
      return corrector
            .corrected(new ProposedFiles(List.of(new ProposedFile(PATH, PROPOSED))),
                  new ReviewItemKey(new OperationKey(operation), new ItemName(item)), correction)
            .stream().findFirst().orElseThrow().content();
   }
}
