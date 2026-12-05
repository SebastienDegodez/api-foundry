package io.github.qa.foundry.app.review;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.domain.proposal.DecisionStamp;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.Ruling;
import io.github.qa.foundry.domain.proposal.Verdict;
import io.github.qa.foundry.infrastructure.persistence.proposal.FileProposalStore;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import java.nio.file.Path;
import java.time.Clock;
import java.time.Instant;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import org.eclipse.microprofile.config.inject.ConfigProperty;
import org.junit.jupiter.api.Test;

/**
 * A proposal under review survives a restart and is the same on every replica
 * sharing the decisions directory (EP-008-S06 AC-01, AC-02, PRD §11
 * Scalability): another store opened on that directory, as a restarted or a
 * second replica opens it, finds the proposal with the decision taken through
 * the HTTP API, and a decision it saves is what the API serves next.
 */
@QuarkusTest
@TestSecurity(user = "Karim", roles = "payments-team")
class ProposalPersistenceApiIT {
   private static final String OPERATION = "PATCH /pastry/{name}";
   private static final String MINIMUM = "boundary.values price 0.01";

   @ConfigProperty(name = "foundry.decisions.directory")
   Path decisions;

   @Test
   void aDecisionTakenOnOneReplicaIsServedByAnotherAndTheOtherWayRound() {
      String id = generated();
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", OPERATION, "itemName", MINIMUM)).when()
            .post("/api/proposals/{id}/items/accept", id).then().statusCode(200);
      int pending = given().accept(ContentType.JSON).when().get("/api/proposals/{id}", id).then().statusCode(200)
            .extract().path("pendingCount");

      FileProposalStore restarted = new FileProposalStore(decisions, Clock.systemUTC());
      Proposal proposal = find(restarted, id);
      assertEquals(pending, proposal.pendingCount(), "the decision taken through the API survives");

      List<String> others = given().accept(ContentType.JSON).when().get("/api/proposals/{id}", id).then().extract()
            .path("items.findAll { it.decision == 'pending' }.collect { it.operation + '|' + it.itemName }");
      String[] other = others.get(0).split("\\|", 2);
      proposal.decide(new ReviewItemKey(new OperationKey(other[0]), new ItemName(other[1])),
            new Ruling(Verdict.accepted(), new DecisionStamp(new Reviewer("Karim"), Instant.now())));
      restarted.save(proposal);

      given().accept(ContentType.JSON).when().get("/api/proposals/{id}", id).then().statusCode(200).body("pendingCount",
            equalTo(pending - 1));
   }

   private static Proposal find(FileProposalStore store, String id) {
      return store.teamSpaces().stream().map(teamSpace -> store.find(new ProposalId(id), teamSpace))
            .flatMap(Optional::stream).findFirst().orElseThrow();
   }

   private static String generated() {
      return given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(ReviewScreenJourneyIT.CONTRACT).toFile(), "application/yaml")
            .multiPart("technique", "boundary-values").when().post("/api/proposals").then().statusCode(201).extract()
            .path("proposalId");
   }
}
