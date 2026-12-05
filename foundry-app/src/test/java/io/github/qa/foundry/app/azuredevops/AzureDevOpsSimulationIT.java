package io.github.qa.foundry.app.azuredevops;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.io.IOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.util.Base64;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The simulated Azure DevOps checks what it is sent (PRD §11 Tests): each JS
 * dispatcher of {@code azure-devops-metadata.yaml} accepts the request Foundry
 * sends and refuses it once broken (another token, path, query or body, or
 * without {@code X-TFS-FedAuthRedirect: Suppress}), so an accepted answer in
 * the connector tests proves what Foundry sent. Needs Docker (Testcontainers).
 */
class AzureDevOpsSimulationIT {
   private static final String REPOSITORY = "3f2a7c1e-5b4d-4e6f-8a9b-0c1d2e3f4a5b";
   private static final String GIT = "/contoso/Payments/_apis/git/repositories/" + REPOSITORY;
   private static final String BASE = "5a9c0e3f1b2d4c6e8f0a1b2c3d4e5f6a7b8c9d0e";
   private static final String PUSHED = "8d2f3b6c4e5a7f9b1c3d4e5f6a7b8c9d0e1f2a3b";
   private static final String ZERO = "0000000000000000000000000000000000000000";
   private static final String RIGHTS = "{'alwaysAllowAdministrators':false,'evaluations':["
         + "{'securityNamespaceId':'2e9eb7ed-3c0a-47d4-87c1-0ffdd275fd87','token':'repoV2/9e8d7c6b-5a4f-4e3d-8c2b-1a0f9e8d7c6b/"
         + REPOSITORY + "','permissions':%s},"
         + "{'securityNamespaceId':'2e9eb7ed-3c0a-47d4-87c1-0ffdd275fd87','token':'repoV2/9e8d7c6b-5a4f-4e3d-8c2b-1a0f9e8d7c6b/"
         + REPOSITORY + "','permissions':16384}]}";
   private static final String PUSH = "{'refUpdates':[{'name':'refs/heads/foundry/order-api-1.3-7f3a9c2e','oldObjectId':'%s'}],"
         + "'commits':[{'comment':'foundry: examples for Order API 1.3','changes':[{'changeType':'add',"
         + "'item':{'path':'%s'},'newContent':{'contentType':'rawtext','content':"
         + "'apiVersion: mocks.microcks.io/v1alpha1\\nkind: APIExamples\\nmetadata:\\n  name: Order API\\n'}}]}]}";
   private static final String PULL_REQUEST = "{'sourceRefName':'refs/heads/foundry/order-api-1.3-7f3a9c2e',"
         + "'targetRefName':'%s','title':'foundry: examples for Order API 1.3','description':'Exemples relus par Karim.'}";
   private static final String REF = "[{'name':'refs/heads/foundry/order-api-1.3-%s','oldObjectId':'%s',"
         + "'newObjectId':'%s'}]";

   @ParameterizedTest(name = "{0}")
   @CsvSource(delimiter = '|', value = {
         // the read of a contract on main, then without its content asked
         "read | GET | /contoso/Payments/_apis/git/repositories/order-api/items?path=%2Fopenapi.yaml&versionDescriptor.versionType=branch&versionDescriptor.version=main&includeContent=true | | 200",
         "read broken | GET | /contoso/Payments/_apis/git/repositories/order-api/items?path=%2Fopenapi.yaml&versionDescriptor.versionType=branch&versionDescriptor.version=main | | 400",
         // the files of main listed, then a listing that also asks a path
         "list | GET | /contoso/Payments/_apis/git/repositories/order-api/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version=main | | 200",
         "list broken | GET | /contoso/Payments/_apis/git/repositories/order-api/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version=main&path=%2F | | 400",
         "list with content | GET | /contoso/Payments/_apis/git/repositories/order-api/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version=main&includeContent=true | | 400",
         // the repository, then one of another project
         "repository | GET | /contoso/Payments/_apis/git/repositories/order-api | | 200",
         "repository broken | GET | /contoso/Claims/_apis/git/repositories/order-api | | 404",
         // the rights evaluated, then another right
         "rights | POST | /contoso/_apis/security/permissionevaluationbatch | RIGHTS 16 | 200",
         "rights broken | POST | /contoso/_apis/security/permissionevaluationbatch | RIGHTS 4 | 400",
         // the base branch listed, then another repository's
         "refs | GET | " + GIT + "/refs?filter=heads%2Fmain | | 200",
         "refs broken | GET | /contoso/Payments/_apis/git/repositories/other/refs?filter=heads%2Fmain | | 400",
         // the branch created at the base commit, then moved from another commit
         "branch created | POST | " + GIT + "/refs | REF 7f3a9c2e " + ZERO + " " + BASE + " | 200",
         "branch created broken | POST | " + GIT + "/refs | REF 7f3a9c2e " + PUSHED + " " + BASE + " | 400",
         // the push moving the created branch from the base commit, then one
         // creating the branch itself, then another file
         "push | POST | " + GIT + "/pushes | PUSH " + BASE + " /examples/order-api-1.3.examples.yaml | 201",
         "push creating the branch | POST | " + GIT + "/pushes | PUSH " + ZERO
               + " /examples/order-api-1.3.examples.yaml | 400",
         "push broken | POST | " + GIT + "/pushes | PUSH " + BASE + " /examples/other.yaml | 400",
         // the pull request onto main, then onto another branch
         "pull request | POST | " + GIT + "/pullrequests | PULL refs/heads/main | 201",
         "pull request broken | POST | " + GIT + "/pullrequests | PULL refs/heads/develop | 400",
         // the branch deleted from the pushed commit, then from another one
         "delete | POST | " + GIT + "/refs | REF unopened " + PUSHED + " " + ZERO + " | 200",
         "delete broken | POST | " + GIT + "/refs | REF unopened " + BASE + " " + ZERO + " | 400",
         // the branch whose push is refused deleted from the base commit, then
         // from the pushed one
         "delete unpushed | POST | " + GIT + "/refs | REF blocked " + BASE + " " + ZERO + " | 200",
         "delete unpushed broken | POST | " + GIT + "/refs | REF blocked " + PUSHED + " " + ZERO + " | 400"})
   void eachDispatcherAcceptsTheRequestFoundrySendsAndRefusesItBroken(String name, String method, String path,
         String body, int status) throws IOException, InterruptedException {
      assertEquals(status, send(method, path, body, token(AzureDevOpsSimulation.WRITE_TOKEN), true), name);
   }

   @ParameterizedTest(name = "{0}")
   @CsvSource(delimiter = '|', value = {"repository | GET | /contoso/Payments/_apis/git/repositories/order-api | | 400",
         "list | GET | /contoso/Payments/_apis/git/repositories/order-api/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version=main | | 400",
         "rights | POST | /contoso/_apis/security/permissionevaluationbatch | RIGHTS 16 | 400",
         "branch created | POST | " + GIT + "/refs | REF 7f3a9c2e " + ZERO + " " + BASE + " | 400",
         "pull request | POST | " + GIT + "/pullrequests | PULL refs/heads/main | 400"})
   void eachDispatcherRefusesARequestWithoutTheSignInPageSuppressed(String name, String method, String path,
         String body, int status) throws IOException, InterruptedException {
      assertEquals(status, send(method, path, body, token(AzureDevOpsSimulation.WRITE_TOKEN), false), name);
   }

   @ParameterizedTest(name = "{0}")
   @CsvSource(delimiter = '|', value = {"no token | GET | /contoso/Payments/_apis/git/repositories/order-api | | | 401",
         "unknown token | GET | /contoso/Payments/_apis/git/repositories/order-api | | Basic Om5vdC1rbm93bg== | 401",
         "read token pushes | POST | " + GIT + "/pushes | PUSH " + BASE
               + " /examples/order-api-1.3.examples.yaml | READ | 401",
         "read token creates the branch | POST | " + GIT + "/refs | REF 7f3a9c2e " + ZERO + " " + BASE
               + " | READ | 401",
         "read token lists | GET | /contoso/Payments/_apis/git/repositories/order-api/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version=main | | READ | 200",
         "unknown token lists | GET | /contoso/Payments/_apis/git/repositories/order-api/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version=main | | Basic Om5vdC1rbm93bg== | 401",
         "read token evaluates | POST | /contoso/_apis/security/permissionevaluationbatch | RIGHTS 16 | READ | 401",
         "code token evaluates | POST | /contoso/_apis/security/permissionevaluationbatch | RIGHTS 16 | CODE | 401",
         "code token pushes | POST | " + GIT + "/pushes | PUSH " + BASE
               + " /examples/order-api-1.3.examples.yaml | CODE | 201",
         "expired token | GET | /contoso/Payments/_apis/git/repositories/order-api | | EXPIRED | 203",
         "expired token pushes | POST | " + GIT + "/pushes | PUSH " + BASE
               + " /examples/order-api-1.3.examples.yaml | EXPIRED | 203"})
   void eachDispatcherChecksTheToken(String name, String method, String path, String body, String authorization,
         int status) throws IOException, InterruptedException {
      String header = switch (String.valueOf(authorization)) {
         case "READ" -> token(AzureDevOpsSimulation.READ_TOKEN);
         case "CODE" -> token(AzureDevOpsSimulation.CODE_TOKEN);
         case "EXPIRED" -> token(AzureDevOpsSimulation.EXPIRED_TOKEN);
         default -> authorization;
      };
      assertEquals(status, send(method, path, body, header, true), name);
   }

   private static int send(String method, String path, String body, String authorization, boolean suppressed)
         throws IOException, InterruptedException {
      HttpRequest.Builder request = HttpRequest.newBuilder(URI.create(AzureDevOpsSimulation.url() + path))
            .header("Accept", "application/json").header("Content-Type", "application/json");
      if (suppressed) {
         request.header("X-TFS-FedAuthRedirect", "Suppress");
      }
      if (authorization != null) {
         request.header("Authorization", authorization);
      }
      String json = body == null ? "" : json(body);
      request.method(method,
            body == null ? HttpRequest.BodyPublishers.noBody() : HttpRequest.BodyPublishers.ofString(json));
      return HttpClient.newHttpClient().send(request.build(), HttpResponse.BodyHandlers.discarding()).statusCode();
   }

   private static String json(String body) {
      String[] words = body.split(" ");
      String template = switch (words[0]) {
         case "RIGHTS" -> RIGHTS;
         case "PUSH" -> PUSH;
         case "PULL" -> PULL_REQUEST;
         default -> REF;
      };
      Object[] values = java.util.Arrays.copyOfRange(words, 1, words.length);
      return String.format(template, values).replace('\'', '"');
   }

   private static String token(String token) {
      return "Basic " + Base64.getEncoder().encodeToString((":" + token).getBytes(StandardCharsets.UTF_8));
   }
}
