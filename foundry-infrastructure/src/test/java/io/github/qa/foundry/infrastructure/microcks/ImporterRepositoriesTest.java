package io.github.qa.foundry.infrastructure.microcks;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.net.URI;
import java.util.Optional;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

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

   // github.com and a GitHub Enterprise Server may both hold payments/order-api:
   // while Foundry reads the Enterprise Server, a github.com file is common
   @ParameterizedTest
   @CsvSource({"https://github.com/payments/order-api/raw/main/openapi.yaml",
         "https://raw.githubusercontent.com/payments/order-api/main/openapi.yaml"})
   void aGitHubComFileNamesNoRepositoryWhileFoundryReadsAnEnterpriseServer(String url) {
      assertEquals(Optional.empty(), ENTERPRISE.of(url));
      assertEquals(Optional.of(new RepositoryName(Forge.GITHUB, "payments/order-api")), GITHUB_COM.of(url));
      assertTrue(ENTERPRISE.unnamedReason(url).contains("GitHub Enterprise Server"), ENTERPRISE.unnamedReason(url));
   }

   // An Azure DevOps file is never a GitHub repository with similar segments,
   // and a GitHub file never an Azure DevOps one
   @ParameterizedTest
   @CsvSource({"https://github.com/contoso/Payments/_git/order-api, GITHUB, contoso/payments",
         "https://dev.azure.com/payments/order-api/_git/order-api, AZURE_DEVOPS, payments/order-api/order-api"})
   void eachUrlNamesARepositoryOfItsOwnForge(String url, Forge forge, String repository) {
      assertEquals(Optional.of(new RepositoryName(forge, repository)), GITHUB_COM.of(url));
   }

   // The forge resolves . and .. when Microcks fetches the file: a team must
   // not name its own repository in a URL that fetches another team's file.
   // Each segment is decoded apart, so an encoded / stays in one segment
   @ParameterizedTest
   @ValueSource(strings = {
         "https://dev.azure.com/a-org/p/_apis/git/repositories/r/../../../../../contoso/Payments/_apis/git/repositories/order-api/items?path=/openapi.yaml",
         "https://dev.azure.com/a-org/p/_git/r/%2E%2E/%2E%2E/%2E%2E/%2E%2E/contoso/Payments/_git/order-api",
         "https://dev.azure.com/../a-org/p/_git/r", "https://dev.azure.com/contoso/Payments/_git/order%2Fapi",
         "https://dev.azure.com/contoso%2FPayments/x/_git/order-api",
         "https://contoso.visualstudio.com/Payments/_git/r/../../../../Other/_git/order-api",
         "https://raw.githubusercontent.com/a-team/r/../../../payments/order-api/main/openapi.yaml",
         "https://github.com/a-team/%2E%2E/payments/order-api/raw/main/openapi.yaml",
         "https://github.com/../a-team/r/raw/main/openapi.yaml",
         "https://api.github.com/repos/a-team/r/contents/../../../../../repos/payments/order-api/contents/openapi.yaml",
         "https://github.com/payments%2Forder-api/x/raw/main/openapi.yaml",
         "https://github.com/payments/order%2Fapi/raw/main/openapi.yaml",
         "https://dev.azure.com/contoso/Payments/_apis/git/repositories/order-api/items%2F..%2F..%2Fevil?path=/openapi.yaml",
         "https://dev.azure.com/contoso/Payments/_git/order-api/..;/other",
         "https://dev.azure.com/contoso/Payments/_git/order-api/..%5C..%5Cother",
         "https://contoso.visualstudio.com/Payments/_git/order-api/x%5Cy",
         "https://github.com/payments/order-api/raw/main/..;/openapi.yaml",
         "https://raw.githubusercontent.com/payments/order-api/main%2F..%2F..%2Fother/openapi.yaml",
         "https://api.github.com/repos/payments/order-api/contents/..%5Cevil",
         "https://github.com/payments/order-api/raw/main/.../openapi.yaml"})
   void aDotSegmentOrAnEncodedSlashNamesNoRepository(String url) {
      assertEquals(Optional.empty(), GITHUB_COM.of(url));
      assertEquals(Optional.empty(), AZURE_DEVOPS_SERVER.of(url));
   }

   // A dot segment that normalization resolves for good leaves the repository
   // the forge fetches from, whatever the URL starts with
   @ParameterizedTest
   @CsvSource({
         "https://dev.azure.com/a-org/p/_git/r/./../../../../contoso/Payments/_git/order-api?path=/openapi.yaml, AZURE_DEVOPS, contoso/Payments/order-api",
         "https://github.example/raw/a-team/r/../../payments/order-api/main/openapi.yaml, GITHUB, payments/order-api",
         "https://dev.azure.com/contoso/Payments/./_git/other/../order-api?path=/openapi.yaml, AZURE_DEVOPS, contoso/Payments/order-api",
         "https://github.example/payments/./order-api/raw/main/openapi.yaml, GITHUB, payments/order-api",
         "https://github.example/api/v3/repos/x/../payments/order-api/contents/openapi.yaml, GITHUB, payments/order-api"})
   void aResolvedPathNamesTheRepositoryTheForgeFetches(String url, Forge forge, String repository) {
      assertEquals(Optional.of(new RepositoryName(forge, repository)), ENTERPRISE.of(url));
   }

   // A repository given by its id says nothing of who holds it: with an
   // organization bound to a team, it would give that team any repository
   @ParameterizedTest
   @ValueSource(strings = {
         "https://dev.azure.com/contoso/Payments/_apis/git/repositories/3411ebc1-d5aa-464f-9615-0b527bc66719/items?path=/openapi.yaml",
         "https://dev.azure.com/contoso/Payments/_git/3411EBC1-D5AA-464F-9615-0B527BC66719"})
   void aRepositoryGivenByItsIdNamesNone(String url) {
      assertEquals(Optional.empty(), GITHUB_COM.of(url));
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {
         "https://gitlab.com/payments/order-api/-/raw/main/openapi.yaml?private_token=secret | its host gitlab.com is neither GitHub nor Azure DevOps",
         "https://dev.azure.com/contoso/Payments%20Team/_git/order-api?token=secret | its path on dev.azure.com names no repository",
         "https://raw.githubusercontent.com/a/../../b | its path on raw.githubusercontent.com names no repository",
         "https://api.github.com/users/payments | its path on api.github.com names no repository",
         "https://tfs.example.com/tfs/C/P/_git/r%20x | its path on tfs.example.com names no repository",
         "https://contoso.visualstudio.com/P/_git/r%20x | its path on contoso.visualstudio.com names no repository",
         "not a url at all | its URL is not readable"})
   void saysWhyAnImporterNamesNoRepositoryWithoutItsUrl(String url, String reason) {
      String said = AZURE_DEVOPS_SERVER.unnamedReason(url);

      assertTrue(said.startsWith(reason), said);
      assertFalse(said.contains("secret"), said);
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
