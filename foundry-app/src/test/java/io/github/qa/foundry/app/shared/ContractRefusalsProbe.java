package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.application.contract.api.ContractNoLongerFound;
import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;

/**
 * Test-only resource: raises the refusals of a contract read by any resource
 * (an audit correction, a contract update), so that RefusalMappersIT proves
 * they are answered by the global mappers whichever resource raised them.
 */
@Path("/api/test/contract-refusals")
public class ContractRefusalsProbe {
   @GET
   @Path("no-longer-found")
   public String noLongerFound() {
      throw new ContractNoLongerFound("Order API 1.3");
   }

   @GET
   @Path("not-readable")
   public String notReadable() {
      throw new ContractNotReadable();
   }
}
