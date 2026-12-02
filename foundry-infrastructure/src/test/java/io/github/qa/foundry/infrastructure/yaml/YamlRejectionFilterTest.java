package io.github.qa.foundry.infrastructure.yaml;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import org.junit.jupiter.api.Test;

/** A rejected example never leaves Foundry; the rest is delivered as is. */
class YamlRejectionFilterTest {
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
           GET /pastry/{name}:
             nominal:
               response:
                 status: "200"
                 body:
                   price: 0.10
             declared-error-404:
               response:
                 status: "404"
         """;

   private final YamlRejectionFilter filter = new YamlRejectionFilter();

   @Test
   void removesTheRejectedExampleAndAnOperationLeftEmpty() {
      ProposedFiles delivered = filter.withoutRejected(files(),
            List.of(key("GET /pastry", "nominal"), key("GET /pastry/{name}", "declared-error-404")));

      assertEquals(List.of(new ProposedFile(PATH, """
            apiVersion: mocks.microcks.io/v1alpha1
            kind: APIExamples
            metadata:
              name: API Pastry
              version: "2.0"
            operations:
              GET /pastry/{name}:
                nominal:
                  response:
                    status: "200"
                    body:
                      price: 0.10
            """)), delivered.stream().toList());
   }

   @Test
   void deliversAFileWithoutRejectedExampleAsProposed() {
      ProposedFiles delivered = filter.withoutRejected(files(), List.of(key("PATCH /pastry/{name}", "nominal")));

      assertEquals(List.of(new ProposedFile(PATH, PROPOSED)), delivered.stream().toList());
   }

   @Test
   void deliversAFileThatIsNoApiExamplesAsProposed() {
      ProposedFile readme = new ProposedFile("README.md", "# not: [yaml");

      ProposedFiles delivered = filter.withoutRejected(new ProposedFiles(List.of(readme)),
            List.of(key("GET /pastry", "nominal")));

      assertEquals(List.of(readme), delivered.stream().toList());
   }

   private static ProposedFiles files() {
      return new ProposedFiles(List.of(new ProposedFile(PATH, PROPOSED)));
   }

   private static ReviewItemKey key(String operation, String item) {
      return new ReviewItemKey(new OperationKey(operation), new ItemName(item));
   }
}
