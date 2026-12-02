package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * File-name stem of an API: the rule's separators and casing beyond the « API
 * Pastry 2.0 » example of the scenarios.
 */
class ApiSlugTest {

   @ParameterizedTest(name = "{0} {1} gives {2}")
   @CsvSource(delimiter = '|', value = {"API Pastry|2.0|api-pastry-2.0", "API Pastry - 2.0|2.0.0|api-pastry-2.0-2.0.0",
         "  (Order) API|1.3|order-api-1.3"})
   void joinsTheLowerCaseWordsOfNameAndVersion(String apiName, String apiVersion, String slug) {
      assertEquals(new ApiSlug(slug), ApiSlug.of(ApiIdentity.of(apiName, apiVersion)));
   }
}
