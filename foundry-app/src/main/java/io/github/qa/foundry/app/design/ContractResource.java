package io.github.qa.foundry.app.design;

import io.github.qa.foundry.app.shared.ContractUpload;
import io.github.qa.foundry.application.design.query.ContractOverview;
import io.github.qa.foundry.application.design.query.InspectContract;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.domain.shared.OperationKey;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.util.List;
import org.jboss.resteasy.reactive.RestForm;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/** Loads a contract and shows what it holds; refuses a non-REST contract. */
@Path("/api/contracts")
public class ContractResource {
   private final InspectContractHandler inspectContract;

   public ContractResource(InspectContractHandler inspectContract) {
      this.inspectContract = inspectContract;
   }

   @POST
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   @Produces(MediaType.APPLICATION_JSON)
   public ContractView load(@RestForm("contract") FileUpload contract) {
      return ContractView.of(inspectContract.handle(new InspectContract(ContractUpload.document(contract))));
   }

   /** A loaded contract as JSON: API name, version and operation keys. */
   public record ContractView(String apiName, String apiVersion, List<String> operations) {
      static ContractView of(ContractOverview overview) {
         return new ContractView(overview.apiName(), overview.apiVersion(),
               overview.operations().stream().map(OperationKey::value).toList());
      }
   }
}
