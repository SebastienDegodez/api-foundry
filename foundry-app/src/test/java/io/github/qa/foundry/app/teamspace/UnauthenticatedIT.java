package io.github.qa.foundry.app.teamspace;

import io.quarkus.test.junit.QuarkusTest;
import org.junit.jupiter.api.Test;

/** Without an identity, no team space is reached (PRD H12, §11 Isolation). */
@QuarkusTest
class UnauthenticatedIT {

   @Test
   void aCallerWithoutIdentityIsRefused() {
      TeamSpaceApi.dictionariesWithoutTeamSpace().then().statusCode(401);
   }
}
