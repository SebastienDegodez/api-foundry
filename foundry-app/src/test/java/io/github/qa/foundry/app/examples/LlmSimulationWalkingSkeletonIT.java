package io.github.qa.foundry.app.examples;

import static org.hamcrest.Matchers.hasSize;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import org.junit.jupiter.api.Test;

@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class LlmSimulationWalkingSkeletonIT {

   // Walking skeleton of S1_Karim obtient un exemple nominal pour chaque
   // opération du contrat compatible OpenAI
   @Test
   void S1_walkingSkeleton_generatesANominalExampleForTheChatCompletionOfTheOpenAiCompatibleContract() {
      FoundryApi.generateExamples(ReferenceDatasets.path(ReferenceDatasets.OPENAI_CONTRACT)).then().statusCode(201)
            .contentType(ContentType.JSON)
            .body("items.findAll { it.operation == 'POST /chat/completions' && it.technique == 'nominal' }",
                  hasSize(1));
   }
}
