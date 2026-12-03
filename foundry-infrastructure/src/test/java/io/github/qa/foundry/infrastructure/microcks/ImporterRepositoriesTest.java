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
 * Enterprise Server; the forms Azure DevOps gives a file, on dev.azure.com, on
 * the legacy {organization}.visualstudio.com and on an Azure DevOps Server; any
 * other URL (GitLab, a plain HTTP server) names no repository (common API).
 */
class ImporterRepositoriesTest {
   private static final URI DEV_AZURE = URI.create("https://dev.azure.com");
   private static final ImporterRepositories GITHUB_COM = new ImporterRepositories(URI.create("https://api.github.com"),
         DEV_AZURE);
   private static final ImporterRepositories ENTERPRISE = new ImporterRepositories(
         URI.create("https://github.example/api/v3"), DEV_AZURE);
   private static final ImporterRepositories AZURE_DEVOPS_SERVER = new ImporterRepositories(
         URI.create("https://api.github.com"), URI.create("https://tfs.example.com/tfs"));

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
   @CsvSource({
         "https://dev.azure.com/contoso/Payments/_apis/git/repositories/order-api/items?path=/openapi.yaml&versionDescriptor.version=main&api-version=7.1, contoso/Payments/order-api",
         "https://dev.azure.com/contoso/Payments/_apis/git/repositories/order-api/items?path=%2Fopenapi.yaml&%24format=octetStream, contoso/Payments/order-api",
         "https://dev.azure.com/contoso/Payments/_git/order-api?path=/openapi.yaml&version=GBmain, contoso/Payments/order-api",
         "https://dev.azure.com/contoso/Payments/_git/order-api, contoso/Payments/order-api",
         "https://www.Dev.Azure.com:443/contoso/Payments/_GIT/order-api?path=/openapi.yaml, contoso/Payments/order-api",
         "https://dev.azure.com/contoso/Pay%2Dments/_git/order%2Dapi?path=/openapi.yaml, contoso/Pay-ments/order-api",
         "https://contoso.visualstudio.com/Payments/_git/order-api?path=/openapi.yaml, contoso/Payments/order-api",
         "https://Contoso.VisualStudio.com/DefaultCollection/Payments/_git/order-api, contoso/Payments/order-api",
         "https://contoso.visualstudio.com/Payments/_apis/git/repositories/order-api/items?path=/openapi.yaml, contoso/Payments/order-api"})
   void readsTheRepositoryOfAnAzureDevOpsFile(String url, String repository) {
      assertEquals(Optional.of(new RepositoryName(Forge.AZURE_DEVOPS, repository)), GITHUB_COM.of(url));
   }

   @ParameterizedTest
   @CsvSource({
         "https://tfs.example.com/tfs/DefaultCollection/Payments/_git/order-api?path=/openapi.yaml, DefaultCollection/Payments/order-api",
         "https://TFS.example.com:443/tfs/DefaultCollection/Payments/_apis/git/repositories/order-api/items?path=/openapi.yaml, DefaultCollection/Payments/order-api",
         "https://dev.azure.com/contoso/Payments/_git/order-api, contoso/Payments/order-api"})
   void readsTheRepositoryOfAnAzureDevOpsServerFile(String url, String repository) {
      assertEquals(Optional.of(new RepositoryName(Forge.AZURE_DEVOPS, repository)), AZURE_DEVOPS_SERVER.of(url));
   }

   @ParameterizedTest
   @CsvSource({"https://contracts.example.com/order-api.yaml", "https://github.com/payments",
         "https://api.github.com/users/payments", "not a url at all", "https://github.example/payments/order-api",
         "https://gitlab.com/payments/order-api/-/raw/main/openapi.yaml",
         "http://contracts.example.com/payments/Payments/_git/order-api",
         "https://dev.azure.com/contoso/Payments/_apis/git/repositories", "https://dev.azure.com/contoso/Payments/_git",
         "https://dev.azure.com/contoso/Payments/order-api",
         "https://dev.azure.com/contoso/Payments/_apis/build/repositories/order-api",
         "https://dev.azure.com/contoso/Payments/_apis/git/items/order-api",
         "https://dev.azure.com/contoso/_git/order-api",
         "https://dev.azure.com/contoso/Payments%20Team/_git/order-api?path=/openapi.yaml",
         "https://visualstudio.com/Payments/_git/order-api",
         "https://contoso.visualstudio.com.example.com/Payments/_git/order-api",
         "https://tfs.example.com/tfs/DefaultCollection/Payments/_git/order-api"})
   void namesNoRepositoryForAnyOtherUrl(String url) {
      assertEquals(Optional.empty(), GITHUB_COM.of(url));
   }

   // An Azure DevOps file is never a GitHub repository with similar segments,
   // and a GitHub file never an Azure DevOps one
   @ParameterizedTest
   @CsvSource({"https://github.com/contoso/Payments/_git/order-api, GITHUB, contoso/payments",
         "https://dev.azure.com/payments/order-api/_git/order-api, AZURE_DEVOPS, payments/order-api/order-api"})
   void eachUrlNamesARepositoryOfItsOwnForge(String url, Forge forge, String repository) {
      assertEquals(Optional.of(new RepositoryName(forge, repository)), GITHUB_COM.of(url));
   }

   @ParameterizedTest
   @CsvSource({"https://tfs.example.com:8443/tfs/DefaultCollection/Payments/_git/order-api",
         "https://tfs.example.com/other/DefaultCollection/Payments/_git/order-api",
         "https://tfs.example.com/tfsx/DefaultCollection/Payments/_git/order-api",
         "https://tfs.example.com/tfs/DefaultCollection/Payments/order-api/_git"})
   void anAzureDevOpsServerNamesOnlyTheRepositoriesUnderItsUrl(String url) {
      assertEquals(Optional.empty(), AZURE_DEVOPS_SERVER.of(url));
   }
}
