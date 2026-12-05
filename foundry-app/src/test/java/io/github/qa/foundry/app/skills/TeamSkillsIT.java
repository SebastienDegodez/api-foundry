package io.github.qa.foundry.app.skills;

import static com.microsoft.playwright.assertions.PlaywrightAssertions.assertThat;
import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.nullValue;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;

import com.microsoft.playwright.BrowserContext;
import com.microsoft.playwright.Locator;
import com.microsoft.playwright.Page;
import com.microsoft.playwright.options.AriaRole;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.review.ReviewScreen;
import io.quarkiverse.playwright.InjectPlaywright;
import io.quarkiverse.playwright.WithPlaywright;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.http.TestHTTPResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import java.net.URL;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.MethodOrderer;
import org.junit.jupiter.api.Order;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestMethodOrder;

/**
 * The skills and agents of the company and of the team through the real entry
 * points (E4.1): the team spaces of {@link SkillsSimulation}, the company's
 * skill in the directory's own {@code .foundry/skills/}, skills-team at a
 * commit, and the OpenAI-compatible endpoint simulated by a real Microcks whose
 * answer depends on the skills the prompt holds. Generating Order API 1.3 gives
 * values shaped by the skills, each citing its skill and commit; after the pull
 * request that changes a skill, the next generation applies the new text and
 * cites the new commit; the malformed skill is refused naming its file; the
 * journal names the skills sent. Zone 5 of the Context screen shows them in a
 * browser, its screenshots in {@code target/screenshots}.
 */
@QuarkusTest
@QuarkusTestResource(value = SkillsSimulation.class, restrictToAnnotatedClass = true)
@WithPlaywright(playwrightAdapter = ConfigurableBrowserAdapter.class)
@TestMethodOrder(MethodOrderer.OrderAnnotation.class)
class TeamSkillsIT {
   private static final String ORDER = "reference/order-api-1.3-skills/order-api-1.3.yaml";
   private static final String VALUE = "items.find { it.operation == 'POST /contracts' }.values.find { it.path == 'request.body.%s' }";

   @InjectPlaywright
   BrowserContext context;

   @TestHTTPResource("/")
   URL index;

   // Walking skeleton of S1 — AC-01: the company's skill shapes the contract
   // number, the value cites it; the team's skill cites its commit
   @Test
   @Order(1)
   @TestSecurity(user = "karim", roles = SkillsSimulation.SPACE)
   void S1_walkingSkeleton_eachValueFollowsItsSkillAndCitesIt() {
      SkillsSimulation.prepare();

      JsonPath proposal = generate();

      assertEquals("\"CT-2026-000123\"", proposal.getString(value("contractNumber") + ".value"));
      assertEquals("ai openai gpt-4o-mini skill acme-contract-numbers",
            proposal.getString(value("contractNumber") + ".origin"));
      assertEquals("\"PAY-FR-12345678\"", proposal.getString(value("paymentReference") + ".value"));
      assertEquals("ai openai gpt-4o-mini skill payments-iban-rules@0b1c2d3",
            proposal.getString(value("paymentReference") + ".origin"));
   }

   // AC-03: the malformed skill is refused naming its file; the others stay
   @Test
   @Order(2)
   @TestSecurity(user = "karim", roles = SkillsSimulation.SPACE)
   void S3_theMalformedSkillIsRefusedNamingItsFile() {
      given().accept(ContentType.JSON).get("/api/skills").then().statusCode(200)
            .body("skills.name", equalTo(List.of("acme-contract-numbers", "payments-iban-rules")))
            .body("skills.from", equalTo(List.of("company", "team"))).body("skills[0].commit", nullValue())
            .body("skills[1].commit", equalTo(SkillsSimulation.FIRST_COMMIT))
            .body("skills[0].description", equalTo("Contract numbers in the house format"))
            .body("skills[0].instructions", nullValue()).body("refused", equalTo(List.of(Map.of("from", "team", "file",
                  ".foundry/skills/broken-skill/SKILL.md", "reason", "SkillDescriptionMissing"))));
   }

   // AC-02: after the pull request that changes payments-iban-rules, the next
   // generation applies the new text and cites the new commit
   @Test
   @Order(3)
   @TestSecurity(user = "karim", roles = SkillsSimulation.SPACE)
   void S2_theNextGenerationAppliesTheNewVersionAndCitesItsCommit() {
      SkillsSimulation.merge("payments-iban-rules", """
            ---
            name: payments-iban-rules
            description: Payment references of the payments team
            ---
            Every `paymentReference` is `PAY-EU-` then eight digits.
            """, SkillsSimulation.SECOND_COMMIT);

      JsonPath proposal = generate();

      assertEquals("\"PAY-EU-12345678\"", proposal.getString(value("paymentReference") + ".value"));
      assertEquals("ai openai gpt-4o-mini skill payments-iban-rules@a41f9c2",
            proposal.getString(value("paymentReference") + ".origin"));
   }

   // §11 Audit: the journal names the skills sent and their commit, never
   // their instructions
   @Test
   @Order(4)
   @TestSecurity(user = "nadia", roles = "foundry-admins")
   void S6_theJournalNamesTheSkillsSent() {
      JsonPath usage = given().accept(ContentType.JSON).get("/api/admin/ai-usage").then().statusCode(200).extract()
            .jsonPath();
      List<Map<String, Object>> calls = usage.getList("latest.findAll { it.teamSpace == 'skills-team' }");
      assertFalse(calls.isEmpty(), usage.prettify());
      assertEquals("acme-contract-numbers, payments-iban-rules@a41f9c2", calls.get(0).get("skill"));
      given().accept(ContentType.JSON).get("/api/admin/ai-usage").then().body("latest.skill",
            hasItem("acme-contract-numbers, payments-iban-rules@0b1c2d3"));
   }

   // Zone 5 of the Context screen: the skills with where each comes from, its
   // commit and its effect, and the refused file with its reason
   @Test
   @Order(5)
   @TestSecurity(user = "karim", roles = SkillsSimulation.SPACE)
   void theContextScreenShowsTheSkillsAndTheRefusedFile() {
      try (BrowserContext karims = ReviewScreen.browser(context.browser())) {
         Page page = karims.newPage();
         page.navigate(index.toString());
         page.getByRole(AriaRole.BUTTON, new Page.GetByRoleOptions().setName("Context").setExact(true)).click();
         Locator zone = page.getByRole(AriaRole.REGION, new Page.GetByRoleOptions().setName("Skills and agents"));
         Locator rows = zone.locator("#team-skills tbody tr");
         assertThat(rows).hasCount(2);
         assertThat(rows.nth(0)).containsText("acme-contract-numbers");
         assertThat(rows.nth(0)).containsText("Company");
         assertThat(rows.nth(0)).containsText("Contract numbers in the house format");
         assertThat(rows.nth(1)).containsText("Team · .foundry/skills/");
         assertThat(rows.nth(1)).containsText("commit a41f9c2");
         assertThat(zone.locator("#refused-skills li"))
               .hasText("Team · .foundry/skills/ .foundry/skills/broken-skill/SKILL.md no description");
         assertThat(zone).containsText("Skills and agents act only through the AI.");
         zone.scrollIntoViewIfNeeded();
         ReviewScreen.screenshot(page, "context-skills");
      }
   }

   private static JsonPath generate() {
      return given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(ORDER).toFile(), "application/yaml").when()
            .post("/api/proposals").then().statusCode(201).extract().jsonPath();
   }

   private static String value(String field) {
      return VALUE.formatted(field);
   }
}
