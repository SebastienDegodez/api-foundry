package io.github.qa.foundry.app.examples;

import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URISyntaxException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;

/**
 * The versioned reference datasets of stories #23, #10, #12 and #83, under
 * {@code src/test/resources/reference/}.
 */
public final class ReferenceDatasets {
   public static final String PASTRY_CONTRACT = "reference/api-pastry-2.0/api-pastry-2.0.yaml";
   static final String PASTRY_EXPECTED_EXAMPLES = "reference/api-pastry-2.0/expected/examples/api-pastry-2.0.examples.yaml";
   static final String ORDER_CONTRACT = "reference/order-api-1.3/order-api-1.3.yaml";
   static final String PAYMENT_CONTRACT = "reference/payment-api-2.1/payment-api-2.1.yaml";
   static final String OPENAI_CONTRACT = "reference/openai-compatible-api-1.0.0/openai.yaml";
   static final String ASYNCAPI_ORDER_EVENTS = "reference/non-rest/order-events.yaml";
   static final String SWAGGER_PASTRY = "reference/non-rest/pastry-swagger-2.0.yaml";
   static final String SHOP_CONTRACT = "reference/shop-api-1.0/shop-api-1.0.yaml";
   static final String API_EXAMPLES_SCHEMA = "schema/APIExamples-v1alpha1-schema.json";

   private ReferenceDatasets() {
   }

   public static Path path(String resource) {
      try {
         return Path.of(ReferenceDatasets.class.getClassLoader().getResource(resource).toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(resource, e);
      }
   }

   static String text(String resource) {
      try {
         return Files.readString(path(resource), StandardCharsets.UTF_8);
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }
}
