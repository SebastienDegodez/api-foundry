package io.github.qa.foundry.app.audit;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.contains;
import static org.hamcrest.Matchers.empty;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.everyItem;
import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.not;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * Feature « Régler les règles d'audit de l'équipe » through the HTTP resources
 * (E1.18, FR-118): each team space settles the level of the rules in
 * {@code .foundry/rules/audit.yaml} (test resources {@code team-spaces}), turns
 * on the rules inspired by the OWASP API Top 10, or turns a rule off. The same
 * Order API 1.3, common, in a real Microcks ({@link TeamAuditRulesSources}) is
 * audited by {@code payments-team} and {@code claims-team}. The Gherkin
 * scenarios run at the use-case level in foundry-application
 * (contract-audit.feature). Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = TeamAuditRulesSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = {"payments-team", "claims-team", "odd-rules-team"})
class TeamAuditRulesApiIT {
   private static final String TEAM_SPACE = "Foundry-Team-Space";

   // AC-01 — Niveau par équipe (FR-118): the same rule, an error for one team
   // and a warning for the other
   @Test
   void AC01_theSameRuleIsAnErrorForPaymentsTeamAndAWarningForClaimsTeam() {
      JsonPath payments = audit("payments-team");
      assertEquals("payments-team v3", payments.getString("ruleset"));
      JsonPath claims = audit("claims-team");
      assertEquals("claims-team v1", claims.getString("ruleset"));

      assertEquals("error", level("payments-team", key(payments, "Order API"), "audit.error-responses v1"));
      assertEquals("warning", level("claims-team", key(claims, "Order API"), "audit.error-responses v1"));
   }

   // AC-02 — Jeu sécurité OWASP: the ten categories, and an operation without a
   // security scheme cites API2:2023
   @Test
   void AC02_theSecuritySetCoversTheTenCategoriesAndAnUnsecuredOperationCitesApi2() {
      given().header(TEAM_SPACE, "payments-team").get("/api/audits/rules").then().statusCode(200)
            .body("ruleset", equalTo("payments-team v3"))
            .body("rules.findAll { it.family == 'security' }.category",
                  contains("API1:2023", "API2:2023", "API3:2023", "API4:2023", "API5:2023", "API6:2023", "API7:2023",
                        "API8:2023", "API9:2023", "API10:2023"))
            .body("rules.find { it.rule == 'audit.naming' }.setting", equalTo("disabled"))
            .body("rules.find { it.rule == 'security.authentication' }.setting", equalTo("error"));

      JsonPath payments = audit("payments-team");
      given().header(TEAM_SPACE, "payments-team").queryParam("contract", key(payments, "Order API"))
            .get("/api/audits/findings").then().statusCode(200)
            .body("findings.citation", hasItem("security.authentication v1"))
            .body("findings.find { it.citation == 'security.authentication v1' }.level", equalTo("error"))
            .body("findings.find { it.citation == 'security.authentication v1' }.arguments[0]", equalTo("API2:2023"));

      given().header(TEAM_SPACE, "claims-team").get("/api/audits/rules").then().statusCode(200).body("rules.family",
            everyItem(not(equalTo("security"))));
   }

   // AC-03 — Règle désactivée: no naming finding, and the audit counts the rule
   // turned off
   @Test
   void AC03_aDisabledRuleGivesNoFindingAndTheAuditCountsIt() {
      JsonPath payments = audit("payments-team");
      assertEquals(List.of("audit.naming v1"), payments.getList("disabledRules"));
      given().header(TEAM_SPACE, "payments-team").queryParam("contract", key(payments, "Order API"))
            .get("/api/audits/findings").then().statusCode(200)
            .body("findings.citation", not(hasItem("audit.naming v1")));
      assertEquals(List.of(), audit("claims-team").getList("disabledRules"));
   }

   // E1.18: a misspelt rule refuses the audit and names the entry, in French too
   @Test
   void aMisspeltRuleRefusesTheAuditAndNamesTheEntry() {
      given().header(TEAM_SPACE, "odd-rules-team").post("/api/audits").then().statusCode(422)
            .body("reason", equalTo("AuditRulesInvalid"))
            .body("message", equalTo(
                  "unknown set, rule or level audit.nameing in .foundry/rules/audit.yaml, or a rule of a set not turned on:"
                        + " the sets are security, the levels error, warning and disabled"));
      given().header(TEAM_SPACE, "odd-rules-team").header("Accept-Language", "fr").get("/api/audits/rules").then()
            .statusCode(422).body("message",
                  equalTo("jeu, règle ou niveau audit.nameing inconnu dans"
                        + " .foundry/rules/audit.yaml, ou règle d'un jeu non activé : le jeu est security, les niveaux"
                        + " error, warning et disabled"));
      given().header(TEAM_SPACE, "odd-rules-team").get("/api/audits").then().statusCode(200)
            .body("ruleset", equalTo("")).body("contracts", empty());
   }

   private static JsonPath audit(String team) {
      return given().header(TEAM_SPACE, team).post("/api/audits").then().statusCode(200).extract().jsonPath();
   }

   private static String level(String team, String contract, String citation) {
      return given().header(TEAM_SPACE, team).queryParam("contract", contract).get("/api/audits/findings").then()
            .statusCode(200).extract().jsonPath()
            .getString("findings.find { it.citation == '" + citation + "' }.level");
   }

   private static String key(JsonPath overview, String apiName) {
      return overview.getList("contracts", Map.class).stream()
            .filter(contract -> apiName.equals(contract.get("apiName")))
            .map(contract -> String.valueOf(contract.get("key"))).findFirst().orElseThrow();
   }
}
