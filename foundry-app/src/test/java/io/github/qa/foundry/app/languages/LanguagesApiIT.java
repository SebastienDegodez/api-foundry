package io.github.qa.foundry.app.languages;

import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertArrayEquals;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * AC-01 and AC-03 of story #30 (FR-121, NFR-008) through the HTTP resources and
 * the real message files and writers: the same message in each person's
 * language, the same files whatever the language.
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class LanguagesApiIT {

   // S2_Claire et Karim lisent le même message chacun dans sa langue
   @ParameterizedTest(name = "{0} → {1}")
   @CsvSource(delimiter = '|', value = {"fr | 1 exemple en attente", "en | 1 example pending",
         "de, fr;q=0.8 | 1 exemple en attente", "de | 1 example pending"})
   void S2_theSameRefusalIsReadInEachPersonsLanguage(String acceptLanguage, String message) {
      Foundry person = Foundry.readIn(acceptLanguage);
      JsonPath review = person.generatePastryExamples();
      person.acceptAllBut(review, 1);

      person.approve(review.getString("proposalId")).then().statusCode(409).body("reason", equalTo("ApprovalRefused"))
            .body("message", equalTo(message));
   }

   // S2_Claire et Karim lisent le même message chacun dans sa langue — the web
   // page's labels
   @ParameterizedTest(name = "{0} → {1}")
   @CsvSource(delimiter = '|', value = {"fr | fr | Générer les exemples", "en | en | Generate examples"})
   void S2_theWebPageLabelsComeInEachPersonsLanguage(String acceptLanguage, String language, String label) {
      Foundry.readIn(acceptLanguage).messages().then().statusCode(200).body("language", equalTo(language))
            .body("messages.'ui.generate'", equalTo(label));
   }

   // S3_Les artefacts générés en anglais puis en français sont identiques
   @Test
   void S3_theFilesGeneratedInEnglishThenFrenchAreIdentical() {
      Foundry inEnglish = Foundry.readIn("en");
      Foundry inFrench = Foundry.readIn("fr");
      JsonPath english = inEnglish.generatePastryExamples();
      JsonPath french = inFrench.generatePastryExamples();

      List<Map<String, String>> englishFiles = english.getList("files");
      assertEquals(englishFiles, french.getList("files"));
      assertArrayEquals(approvedArchive(inEnglish, english), approvedArchive(inFrench, french));
   }

   private static byte[] approvedArchive(Foundry person, JsonPath review) {
      person.acceptAllBut(review, 0);
      person.approve(review.getString("proposalId")).then().statusCode(200);
      return person.downloadArchive(review.getString("proposalId")).then().statusCode(200).extract().asByteArray();
   }
}
