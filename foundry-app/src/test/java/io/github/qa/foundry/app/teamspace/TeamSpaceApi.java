package io.github.qa.foundry.app.teamspace;

import static io.restassured.RestAssured.given;

import io.restassured.http.ContentType;
import io.restassured.response.Response;
import io.restassured.specification.RequestSpecification;
import java.net.URISyntaxException;
import java.nio.file.Path;

/**
 * The HTTP resources of foundry-app as story #32 calls them, in the team space
 * named by the {@code Foundry-Team-Space} header (none: the caller's only team
 * space):
 * <ul>
 * <li>{@code GET /api/team-space}: RetrieveTeamSettings; 200 with
 * {@code teamSpace}, {@code seed}, {@code prLanguage};</li>
 * <li>{@code GET /api/team-space/dictionaries}: ListDictionaries; 200 with
 * {@code names};</li>
 * <li>{@code POST /api/proposals} and {@code GET /api/proposals/{id}}: as in
 * story #23, within the team space; 422 {@code SeedMissing} without seed;</li>
 * <li>403 {@code NotATeamSpaceMember} for a team space the caller does not
 * belong to, 400 {@code TeamSpaceNotChosen} without header for a caller of
 * several team spaces, 401 without identity.</li>
 * </ul>
 */
final class TeamSpaceApi {
   static final String PASTRY_CONTRACT = "reference/api-pastry-2.0/api-pastry-2.0.yaml";
   private static final String TEAM_SPACE_HEADER = "Foundry-Team-Space";

   private TeamSpaceApi() {
   }

   static Response settings(String teamSpace) {
      return in(teamSpace).accept(ContentType.JSON).when().get("/api/team-space");
   }

   static Response dictionaries(String teamSpace) {
      return in(teamSpace).accept(ContentType.JSON).when().get("/api/team-space/dictionaries");
   }

   static Response dictionariesWithoutTeamSpace() {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).when()
            .get("/api/team-space/dictionaries");
   }

   static Response generateExamples(String teamSpace) {
      return in(teamSpace).accept(ContentType.JSON)
            .multiPart("contract", resource(PASTRY_CONTRACT).toFile(), "application/yaml").when()
            .post("/api/proposals");
   }

   static Response retrieveProposal(String teamSpace, String proposalId) {
      return in(teamSpace).accept(ContentType.JSON).when().get("/api/proposals/{id}", proposalId);
   }

   private static RequestSpecification in(String teamSpace) {
      return given().header("Accept-Language", "fr").header(TEAM_SPACE_HEADER, teamSpace);
   }

   static Path resource(String name) {
      try {
         return Path.of(TeamSpaceApi.class.getClassLoader().getResource(name).toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(name, e);
      }
   }
}
