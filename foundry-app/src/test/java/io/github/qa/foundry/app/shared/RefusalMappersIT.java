package io.github.qa.foundry.app.shared;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.equalTo;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import org.junit.jupiter.api.Test;

/**
 * The refusals of a contract read answer the same from every resource that
 * reads one (E1.15, E2.13): a contract its source no longer holds is a 404, a
 * contract the minimal patch cannot read a 422, with their message, never a
 * 500. They were mapped by the audit correction's resource alone, so the
 * contract update of the divergence follow-up answered 500.
 */
@QuarkusTest
@TestSecurity(user = "ines", roles = "follow-up-team")
class RefusalMappersIT {
   @Test
   void aContractNoLongerInItsSourceIsNotFound() {
      given().header("Accept-Language", "en").get("/api/test/contract-refusals/no-longer-found").then().statusCode(404)
            .body("reason", equalTo("ContractNoLongerFound")).body("message", containsString("Order API 1.3"));
   }

   @Test
   void aContractThePatchCannotReadIsUnprocessable() {
      given().header("Accept-Language", "en").get("/api/test/contract-refusals/not-readable").then().statusCode(422)
            .body("reason", equalTo("ContractNotReadable"));
   }
}
