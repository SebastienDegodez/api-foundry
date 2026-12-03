package io.github.qa.foundry.infrastructure.microcks;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.net.URI;
import java.util.Optional;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The repository a Microcks importer reads, told from its URL (API ownership
 * rule): the forms GitHub gives a file, on github.com and on a GitHub
 * Enterprise Server; any other URL names no repository (common API).
 */
class ImporterRepositoriesTest {
   private static final ImporterRepositories GITHUB_COM = new ImporterRepositories(
         URI.create("https://api.github.com"));
   private static final ImporterRepositories ENTERPRISE = new ImporterRepositories(
         URI.create("https://github.example/api/v3"));

   @ParameterizedTest
   @CsvSource({"https://raw.githubusercontent.com/payments/order-api/main/openapi.yaml, payments/order-api",
         "https://github.com/payments/order-api/raw/main/contracts/openapi.yaml, payments/order-api",
         "https://github.com/payments/order-api/blob/main/openapi.yaml?raw=true, payments/order-api",
         "https://GitHub.com/payments/order-api.git, payments/order-api",
         "https://www.github.com/Payments/Order-API/raw/main/openapi.yaml, payments/order-api",
         "https://api.github.com:443/repos/payments/order-api/contents/openapi.yaml, payments/order-api",
         "https://api.github.com/repos/payments/order-api/contents/openapi.yaml?ref=main, payments/order-api"})
   void readsTheRepositoryOfAGitHubFile(String url, String repository) {
      assertEquals(Optional.of(new RepositoryName(Forge.GITHUB, repository)), GITHUB_COM.of(url));
   }

   @ParameterizedTest
   @CsvSource({"https://github.example/payments/order-api/raw/main/openapi.yaml, payments/order-api",
         "https://github.example/raw/payments/order-api/main/openapi.yaml, payments/order-api",
         "https://github.example/api/v3/repos/payments/order-api/contents/openapi.yaml, payments/order-api",
         "https://GITHUB.example:443/api/v3/repos/payments/order-api/contents/openapi.yaml, payments/order-api"})
   void readsTheRepositoryOfAGitHubEnterpriseServerFile(String url, String repository) {
      assertEquals(Optional.of(new RepositoryName(Forge.GITHUB, repository)), ENTERPRISE.of(url));
   }

   @ParameterizedTest
   @CsvSource({"https://contracts.example.com/order-api.yaml", "https://github.com/payments",
         "https://api.github.com/users/payments", "not a url at all", "https://github.example/payments/order-api",
         "https://dev.azure.com/payments/orders/_apis/git/repositories/order-api/items?path=openapi.yaml"})
   void namesNoRepositoryForAnyOtherUrl(String url) {
      assertEquals(Optional.empty(), GITHUB_COM.of(url));
   }
}
